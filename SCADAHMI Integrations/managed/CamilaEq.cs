using System.Diagnostics;
using System.Net.WebSockets;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;

public static class CamillaConfig
{
    public static JsonObject Build(AudioIo io, int outputChannels, IReadOnlyList<ChannelEqProfile> profiles)
    {
        if (outputChannels < 2) throw new ArgumentOutOfRangeException(nameof(outputChannels));
        if (profiles.Any(p => p.ChannelIndex < 0 || p.ChannelIndex >= outputChannels))
            throw new ArgumentException("An EQ profile refers to a channel that is not present on the output device.");

        var filters = new JsonObject();
        var pipeline = new JsonArray();
        var mixers = new JsonObject();
        var mapping = new JsonArray();

        // Expand the stereo capture stream to the physical output channel count.
        // Each even output channel receives the left source; each odd channel receives the right source.
        for (int channel = 0; channel < outputChannels; channel++)
        {
            mapping.Add(new JsonObject
            {
                ["dest"] = channel,
                ["sources"] = new JsonArray(new JsonObject
                {
                    ["channel"] = channel % 2,
                    ["gain"] = 0,
                    ["inverted"] = false
                })
            });
        }
        mixers["stereo_to_outputs"] = new JsonObject
        {
            ["channels"] = new JsonObject { ["in"] = 2, ["out"] = outputChannels },
            ["mapping"] = mapping
        };
        pipeline.Add(new JsonObject { ["type"] = "Mixer", ["name"] = "stereo_to_outputs" });

        var profilesByChannel = profiles.ToDictionary(p => p.ChannelIndex, p => p.Profile);
        for (int channel = 0; channel < outputChannels; channel++)
        {
            EqProfile eq = profilesByChannel.TryGetValue(channel, out EqProfile? saved)
                ? saved
                : new EqProfile(Array.Empty<EqBand>());
            Validate(io, eq);
            var names = new List<string>();
            string prefix = $"channel{channel}_";

            double peakDb = eq.Bands.Count == 0 ? 0 : Biquad.PeakResponseDb(eq.Bands, io.SampleRate);
            if (peakDb > 0.05)
            {
                string name = prefix + "preamp";
                filters[name] = new JsonObject
                {
                    ["type"] = "Gain",
                    ["parameters"] = new JsonObject { ["gain"] = Math.Round(-(peakDb + EqProfile.HeadroomMarginDb), 2) }
                };
                names.Add(name);
            }

            for (int i = 0; i < eq.Bands.Count; i++)
            {
                EqBand band = eq.Bands[i];
                string name = prefix + $"band{i + 1}";
                filters[name] = new JsonObject
                {
                    ["type"] = "Biquad",
                    ["parameters"] = new JsonObject
                    {
                        ["type"] = band.Type.ToString(),
                        ["freq"] = band.FreqHz,
                        ["gain"] = band.GainDb,
                        ["q"] = band.Q
                    }
                };
                names.Add(name);
            }

            string limiter = prefix + "limiter";
            filters[limiter] = new JsonObject
            {
                ["type"] = "Limiter",
                ["parameters"] = new JsonObject { ["clip_limit"] = -0.5 }
            };
            names.Add(limiter);
            pipeline.Add(new JsonObject
            {
                ["type"] = "Filter",
                ["channels"] = new JsonArray(channel),
                ["names"] = new JsonArray(names.Select(n => (JsonNode)n).ToArray())
            });
        }

        var devices = new JsonObject
        {
            ["samplerate"] = io.SampleRate,
            ["chunksize"] = io.ChunkSize,
            ["enable_rate_adjust"] = true,
            ["resampler"] = new JsonObject { ["type"] = "AsyncSinc", ["profile"] = "Balanced" },
            ["capture"] = new JsonObject
            {
                ["type"] = "CoreAudio",
                ["channels"] = 2,
                ["device"] = io.CaptureDevice
            },
            ["playback"] = new JsonObject
            {
                ["type"] = "CoreAudio",
                ["channels"] = outputChannels,
                ["device"] = io.PlaybackDevice
            }
        };
        if (io.CaptureSampleRate is int csr) devices["capture_samplerate"] = csr;

        return new JsonObject
        {
            ["devices"] = devices,
            ["filters"] = filters,
            ["mixers"] = mixers,
            ["pipeline"] = pipeline
        };
    }

    /// <summary>
    /// Writes the config for the CLI. 
    /// JSON is valid YAML, so no YAML library is needed.
    /// </summary>
    public static void WriteFile(string path, JsonObject config)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, config.ToJsonString());
        File.Move(tmp, path, overwrite: true);
    }

    private static void Validate(AudioIo io, EqProfile eq)
    {
        if (eq.Bands.Count > EqProfile.MaxBands)
            throw new ArgumentException($"At most {EqProfile.MaxBands} bands.");

        foreach (var b in eq.Bands)
        {
            double maxFreq = Math.Min(20000, io.SampleRate * 0.45);
            if (b.FreqHz < 20 || b.FreqHz > maxFreq)
                throw new ArgumentException($"Frequency {b.FreqHz} Hz out of range (20-{maxFreq:0} Hz).");
            if (b.GainDb > EqProfile.MaxBoostDb || b.GainDb < EqProfile.MaxCutDb)
                throw new ArgumentException($"Gain {b.GainDb} dB out of range ({EqProfile.MaxCutDb}..+{EqProfile.MaxBoostDb}).");
            if (b.Q < 0.1 || b.Q > 20)
                throw new ArgumentException($"Q {b.Q} out of range (0.1-20).");
        }
    }
}

internal static class Biquad
{
    // https://www.w3.org/TR/audio-eq-cookbook/
    // Returns the coeffecients needed to equate a single band.
    private static (double b0, double b1, double b2, double a0, double a1, double a2) Coeffs(EqBand b, int fs)
    {
        double A = Math.Pow(10, b.GainDb / 40.0);
        double w0 = 2 * Math.PI * b.FreqHz / fs;
        double cos = Math.Cos(w0), sin = Math.Sin(w0);
        double alpha = sin / (2 * b.Q);

        switch (b.Type)
        {
            case BandType.Peaking:
                return (1 + alpha * A, -2 * cos, 1 - alpha * A,
                        1 + alpha / A, -2 * cos, 1 - alpha / A);

            case BandType.Lowshelf:
            {
                double s = 2 * Math.Sqrt(A) * alpha;
                return (A * ((A + 1) - (A - 1) * cos + s),
                        2 * A * ((A - 1) - (A + 1) * cos),
                        A * ((A + 1) - (A - 1) * cos - s),
                        (A + 1) + (A - 1) * cos + s,
                        -2 * ((A - 1) + (A + 1) * cos),
                        (A + 1) + (A - 1) * cos - s);
            }

            default:
            {
                double s = 2 * Math.Sqrt(A) * alpha;
                return (A * ((A + 1) + (A - 1) * cos + s),
                        -2 * A * ((A - 1) + (A + 1) * cos),
                        A * ((A + 1) + (A - 1) * cos - s),
                        (A + 1) - (A - 1) * cos + s,
                        2 * ((A - 1) - (A + 1) * cos),
                        (A + 1) - (A - 1) * cos - s);
            }
        }
    }

    /// <summary>Maximum of the cascaded magnitude response (dB) over 20 Hz - 20 kHz.</summary>
    public static double PeakResponseDb(IEnumerable<EqBand> bands, int fs)
    {
        var cs = bands.Select(b => Coeffs(b, fs)).ToArray();
        double peak = double.NegativeInfinity;

        for (int i = 0; i < 600; i++)
        {
            double f = 20 * Math.Pow(1000, i / 599.0);
            double w = 2 * Math.PI * f / fs;
            var z1 = Complex.FromPolarCoordinates(1, -w);
            var z2 = z1 * z1;

            double db = 0;
            foreach (var c in cs)
            {
                var num = c.b0 + c.b1 * z1 + c.b2 * z2;
                var den = c.a0 + c.a1 * z1 + c.a2 * z2;
                db += 20 * Math.Log10(num.Magnitude / den.Magnitude);
            }
            peak = Math.Max(peak, db);
        }
        return peak;
    }
}

/// <summary>Runs the bundled camilladsp binary and restarts it if it dies
/// (e.g. the HDMI device disappeared because the TV went to sleep).</summary>
public sealed class CamillaHost : IAsyncDisposable
{
    private readonly string _exe;
    private readonly string _configPath;
    private Process? _current;

    public int Port { get; }
    public event Action<string>? Log;

    public CamillaHost(string exePath, string configPath, int port = 1234)
    {
        _exe = exePath;
        _configPath = configPath;
        Port = port;
    }

    /// <summary>Runs until cancelled. Re-reads the config file on every (re)start.</summary>
    public async Task RunSupervisedAsync(CancellationToken ct)
    {
        var delay = TimeSpan.FromSeconds(1);

        while (!ct.IsCancellationRequested)
        {
            var started = DateTime.UtcNow;
            using var p = Launch();
            _current = p;

            try { await p.WaitForExitAsync(ct); }
            catch (OperationCanceledException) { TryKill(p); throw; }

            Log?.Invoke($"[host] camilladsp exited with code {p.ExitCode}");

            delay = DateTime.UtcNow - started > TimeSpan.FromSeconds(30)
                ? TimeSpan.FromSeconds(1)
                : TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, 15));

            await Task.Delay(delay, ct);
        }
    }

    private Process Launch()
    {
        var psi = new ProcessStartInfo(_exe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var a in new[] { "-p", Port.ToString(), "-a", "127.0.0.1", _configPath })
            psi.ArgumentList.Add(a);

        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        p.OutputDataReceived += (_, e) => { if (e.Data != null) Log?.Invoke(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) Log?.Invoke(e.Data); };
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        return p;
    }

    /// <summary>Pushes a new config into the running process (no process restart).</summary>
    public async Task ApplyAsync(JsonObject config, CancellationToken ct = default)
    {
        using var ws = await ConnectWithRetryAsync(
            new Uri($"ws://127.0.0.1:{Port}"), ct);

        var cmd = new JsonObject { ["SetConfigJson"] = config.ToJsonString() };

        await ws.SendAsync(
            Encoding.UTF8.GetBytes(cmd.ToJsonString()),
            WebSocketMessageType.Text, true, ct);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));

        var reply = await ReceiveTextAsync(ws, timeout.Token);

        var result = JsonNode.Parse(reply)?
            ["SetConfigJson"]?["result"]?.GetValue<string>();

        if (result != "Ok")
            throw new InvalidOperationException(
                $"CamillaDSP rejected the config: {reply}");

        if (ws.State == WebSocketState.Open)
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, null, ct);
    }

    private async Task<ClientWebSocket> ConnectWithRetryAsync(
    Uri uri, CancellationToken ct)
    {
        for (int attempt = 0; attempt <= 10; attempt++)
        {
            var ws = new ClientWebSocket();

            try
            {
                await ws.ConnectAsync(uri, ct);
                return ws;
            }
            catch (WebSocketException) when (attempt < 10)
            {
                ws.Dispose();
                await Task.Delay(500, ct);
            }
            catch
            {
                ws.Dispose();
                throw;
            }
        }

        throw new InvalidOperationException("Unable to connect to CamillaDSP.");
    }

    private static async Task<string> ReceiveTextAsync(ClientWebSocket ws, CancellationToken ct)
    {
        var buf = new byte[8192];
        using var ms = new MemoryStream();
        WebSocketReceiveResult r;
        do
        {
            r = await ws.ReceiveAsync(buf, ct);
            ms.Write(buf, 0, r.Count);
        } while (!r.EndOfMessage);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static void TryKill(Process p)
    {
        try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { /* already gone */ }
    }

    public ValueTask DisposeAsync()
    {
        if (_current != null) TryKill(_current);
        return ValueTask.CompletedTask;
    }
}