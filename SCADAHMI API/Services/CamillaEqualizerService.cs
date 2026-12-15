using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SCADAHMI_API.Data;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>Discovers real CoreAudio outputs, persists profiles by hardware UID and applies them through CamillaDSP.</summary>
public sealed class CamillaEqualizerService : IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<CamillaEqualizerService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly object _gate = new();
    private DeviceRegistry? _registry;
    private CamillaHost? _host;
    private Task? _hostTask;
    private CancellationTokenSource? _hostCancellation;
    private DetectedAudio? _routedAudio;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public CamillaEqualizerService(IConfiguration configuration, ILogger<CamillaEqualizerService> logger, IServiceScopeFactory scopeFactory)
    {
        _configuration = configuration;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    /// <summary>Call after database migrations. Discovered endpoints are registered and their saved EQs restored.</summary>
    public void Discover(DeviceRegistry registry)
    {
        _registry = registry;
        if (!OperatingSystem.IsMacOS())
        {
            _logger.LogWarning("CoreAudio output discovery is only available on macOS; no AudioOutputChannel devices were registered.");
            return;
        }

        IReadOnlyList<AudioDevice> outputs;
        try
        {
            outputs = CoreAudioDevices.ListOutputs()
                .Where(d => d.OutputChannels >= 2 && !DeviceSelection.IsLoopback(d))
                .ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CoreAudio output discovery failed.");
            return;
        }
        using IServiceScope scope = _scopeFactory.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = db.AudioOutputChannelProfiles.ToDictionary(x => x.Uid, StringComparer.Ordinal);

        foreach (AudioDevice audio in outputs)
        {
            for (int channel = 0; channel < audio.OutputChannels; channel++)
            {
                string uid = ChannelUid(audio.Uid, channel);
                string name = $"{audio.Name} (channel {channel + 1})";
                var output = new AudioOutputChannel(uid, audio.Uid, name, channel, audio.OutputChannels, audio.NominalRate);
                if (saved.TryGetValue(uid, out AudioOutputChannelProfile? row))
                {
                    try
                    {
                        output.SetEqualizer(JsonSerializer.Deserialize<EqProfile>(row.ProfileJson, _json)
                            ?? new EqProfile(Array.Empty<EqBand>()));
                    }
                    catch (JsonException ex) { _logger.LogWarning(ex, "Ignoring invalid saved EQ for {DeviceUid}.", uid); }
                    row.CoreAudioUid = audio.Uid;
                    row.ChannelIndex = channel;
                    row.Name = name;
                    row.OutputChannels = audio.OutputChannels;
                }
                registry.Subscribe(output);
            }
        }
        db.SaveChanges();
        _logger.LogInformation("Discovered {Count} physical CoreAudio output device(s).", outputs.Count);

        // CamillaDSP has one active playback endpoint in this project. Restore the
        // last selected physical device, including after a crash left BlackHole as
        // the system default output.
        AudioDevice? defaultOutput = CoreAudioDevices.DefaultOutput();
        string? activeCoreAudioUid = db.AudioOutputChannelProfiles
            .Where(x => x.IsActiveOutput)
            .AsEnumerable()
            .OrderByDescending(x => x.UpdatedAt)
            .Select(x => x.CoreAudioUid)
            .FirstOrDefault();
        if (activeCoreAudioUid is null && defaultOutput is not null && !DeviceSelection.IsLoopback(defaultOutput))
        {
            activeCoreAudioUid = db.AudioOutputChannelProfiles
                .Where(x => x.CoreAudioUid == defaultOutput.Uid)
                .Select(x => x.CoreAudioUid)
                .FirstOrDefault();
        }
        AudioOutputChannel? active = activeCoreAudioUid is null ? null : registry.GetDevicesOfType<AudioOutputChannel>()
            .FirstOrDefault(x => x.CoreAudioUid == activeCoreAudioUid);
        if (active is null && defaultOutput is not null && !DeviceSelection.IsLoopback(defaultOutput))
        {
            active = registry.GetDevicesOfType<AudioOutputChannel>()
                .FirstOrDefault(x => x.CoreAudioUid == defaultOutput.Uid);
        }
        if (active is not null)
        {
            try { Apply(active.Uid, active.Equalizer); }
            catch (Exception ex) { _logger.LogWarning(ex, "Could not restore the saved EQ for output {OutputName}.", active.Name); }
        }
    }

    public void Apply(string deviceUid, EqProfile profile)
    {
        lock (_gate)
        {
            AudioOutputChannel output = _registry?.GetDevicesOfType<AudioOutputChannel>().FirstOrDefault(x => x.Uid == deviceUid)
                ?? throw new InvalidOperationException("The requested output channel is not currently connected.");
            AudioDevice audio = CoreAudioDevices.ListOutputs().FirstOrDefault(x => x.Uid == output.CoreAudioUid)
                ?? throw new InvalidOperationException("The requested CoreAudio output disappeared.");
            string captureName = _configuration["CamillaDSP:CaptureDevice"] is { Length: > 0 } c ? c : "BlackHole 2ch";
            string executable = RequiredSetting("ExecutablePath");
            string configPath = Path.GetFullPath(_configuration["CamillaDSP:ConfigPath"] ?? Path.Combine(AppContext.BaseDirectory, "camilladsp.yml"));
            int sampleRate = DeviceSelection.PickRate(audio);
            int chunkSize = _configuration.GetValue("CamillaDSP:ChunkSize", 1024);
            int port = _configuration.GetValue("CamillaDSP:Port", 1234);
            var io = new AudioIo(captureName, audio.Name, sampleRate, ChunkSize: chunkSize);

            if (!File.Exists(executable))
            {
                throw new FileNotFoundException(
                    $"CamillaDSP executable was not found: {executable}",
                    executable);
            }

            if (OperatingSystem.IsMacOS())
            {
                UnixFileMode mode = File.GetUnixFileMode(executable);

                if ((mode & (UnixFileMode.UserExecute |
                            UnixFileMode.GroupExecute |
                            UnixFileMode.OtherExecute)) == 0)
                {
                    throw new UnauthorizedAccessException(
                        $"CamillaDSP executable does not have execute permissions: {executable}");
                }
            }

            using IServiceScope scope = _scopeFactory.CreateScope();
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            AudioOutputChannelProfile? row = db.AudioOutputChannelProfiles.Find(deviceUid);
            if (row is null)
            {
                row = new AudioOutputChannelProfile { Uid = deviceUid };
                db.AudioOutputChannelProfiles.Add(row);
            }
            row.CoreAudioUid = output.CoreAudioUid;
            row.ChannelIndex = output.ChannelIndex;
            row.Name = output.Name;
            row.OutputChannels = output.OutputChannels;
            row.ProfileJson = JsonSerializer.Serialize(profile, _json);
            row.UpdatedAt = DateTimeOffset.UtcNow;
            foreach (AudioOutputChannelProfile existing in db.AudioOutputChannelProfiles)
                existing.IsActiveOutput = existing.CoreAudioUid == output.CoreAudioUid;
            row.IsActiveOutput = true;

            List<ChannelEqProfile> allProfiles = db.AudioOutputChannelProfiles
                .Where(x => x.CoreAudioUid == output.CoreAudioUid && x.ChannelIndex < audio.OutputChannels)
                .AsEnumerable()
                .Where(x => x.ChannelIndex != output.ChannelIndex)
                .Select(x => new ChannelEqProfile(x.ChannelIndex,
                    JsonSerializer.Deserialize<EqProfile>(x.ProfileJson, _json) ?? new EqProfile(Array.Empty<EqBand>())))
                .ToList();
            allProfiles.Add(new ChannelEqProfile(output.ChannelIndex, profile));
            JsonObject config = CamillaConfig.Build(io, audio.OutputChannels, allProfiles);
            Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
            // Keep the supervisor's restart config in sync with the live WebSocket config.
            CamillaConfig.WriteFile(configPath, config);
            if (_host is null)
            {
                var host = new CamillaHost(executable, configPath, port);
                _host = host;
                host.Log += message => _logger.LogInformation("CamillaDSP: {Message}", message);
                _hostCancellation = new CancellationTokenSource();
                _hostTask = Task.Run(() => host.RunSupervisedAsync(_hostCancellation.Token));
            }
            _host!.ApplyAsync(config).GetAwaiter().GetResult();
            db.SaveChanges();

            if (_configuration.GetValue("CamillaDSP:EngageSystemRouting", false) && _routedAudio is null)
            {
                if (!OperatingSystem.IsMacOS()) throw new PlatformNotSupportedException("System audio routing is available only on macOS.");
                AudioDevice capture = CoreAudioDevices.ListOutputs().FirstOrDefault(d => d.Name == captureName)
                    ?? throw new InvalidOperationException($"Capture device '{captureName}' was not found.");
                var detected = new DetectedAudio(io, audio, capture);
                SystemRouting.Engage(detected);
                _routedAudio = detected;
            }

        }
    }

    private static string ChannelUid(string coreAudioUid, int channelIndex) => $"{coreAudioUid}::channel-{channelIndex}";

    private string RequiredSetting(string name) => _configuration[$"CamillaDSP:{name}"] is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"CamillaDSP is not configured. Set 'CamillaDSP:{name}' in appsettings.json.");

    public void Dispose()
    {
        lock (_gate)
        {
            if (_routedAudio is not null)
            {
                try { SystemRouting.Release(_routedAudio); }
                catch (Exception ex) { _logger.LogWarning(ex, "Could not restore the previous audio output."); }
                _routedAudio = null;
            }
            _hostCancellation?.Cancel();
            _host?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            try { _hostTask?.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { _logger.LogWarning(ex, "CamillaDSP host stopped with an error."); }
            _hostCancellation?.Dispose();
        }
    }
}
