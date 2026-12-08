using System.Diagnostics;
using System.Text.Json;

namespace SCADAHMI_Project;

/// <summary>
/// Controls the macOS now-playing app through MediaRemote. Play and Pause are
/// explicit commands, checked against the real player state before and after,
/// so "success" means the player is now in the requested state.
/// <para>
/// Direct MediaRemote access works up to macOS 15.3 and is blocked from 15.4;
/// on a blocked system every request fails with
/// <see cref="PlaybackStatus.Unsupported"/>.
/// </para>
/// </summary>
public sealed class MediaRemotePlaybackController : IPlaybackController
{
    private const int CommandPlay = 0;
    private const int CommandPause = 1;
    private const int CommandTogglePlayPause = 2;
    private const int CommandNextTrack = 4;
    private const int CommandPreviousTrack = 5;

    private readonly IMediaRemoteBridge bridge;
    private readonly TimeSpan confirmTimeout;
    private readonly TimeSpan pollInterval;

    /// <param name="bridge">The native layer.</param>
    /// <param name="confirmTimeout">How long to wait for the player to reach the requested state.</param>
    /// <param name="pollInterval">How often to check while waiting.</param>
    public MediaRemotePlaybackController(
        IMediaRemoteBridge bridge,
        TimeSpan? confirmTimeout = null,
        TimeSpan? pollInterval = null)
    {
        this.bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        this.confirmTimeout = confirmTimeout ?? TimeSpan.FromMilliseconds(1500);
        this.pollInterval = pollInterval ?? TimeSpan.FromMilliseconds(100);
    }

    public PlaybackResult Play() => SetPlaying(wantPlaying: true);

    public PlaybackResult Pause() => SetPlaying(wantPlaying: false);

    public PlaybackResult TogglePlayPause()
    {
        PlaybackResult read = TryGetState(out PlaybackState before);
        if (!read.Succeeded)
        {
            return read;
        }

        if (!before.HasPlayer)
        {
            return NoPlayer();
        }

        int code = bridge.SendCommand(CommandTogglePlayPause);
        return code == MediaRemoteCodes.Ok
            ? WaitForPlaying(expected: !before.IsPlaying, before.BundleId)
            : FromCode(code);
    }

    public PlaybackResult NextTrack() => SendWhenPlayerExists(CommandNextTrack);

    public PlaybackResult PreviousTrack() => SendWhenPlayerExists(CommandPreviousTrack);

    public PlaybackResult Seek(double positionSeconds)
    {
        if (!double.IsFinite(positionSeconds) || positionSeconds < 0)
        {
            return PlaybackResult.Failure(
                PlaybackStatus.InvalidArgument,
                "The seek position must be 0 or more seconds.");
        }

        PlaybackResult read = TryGetState(out PlaybackState state);
        if (!read.Succeeded)
        {
            return read;
        }

        if (!state.HasPlayer)
        {
            return NoPlayer();
        }

        int code = bridge.SetElapsed(positionSeconds);
        return code == MediaRemoteCodes.Ok
            ? PlaybackResult.Success("Seek sent; the player's final position is not confirmed.")
            : FromCode(code);
    }

    public PlaybackResult TryGetState(out PlaybackState state)
    {
        int code = bridge.GetStateJson(out string? json);
        if (code != MediaRemoteCodes.Ok || json is null)
        {
            state = PlaybackState.Empty;
            return FromCode(code);
        }

        try
        {
            state = Parse(json);
            return PlaybackResult.Success();
        }
        catch (JsonException ex)
        {
            state = PlaybackState.Empty;
            return PlaybackResult.Failure(
                PlaybackStatus.Failed,
                $"The native library returned unreadable state: {ex.Message}");
        }
    }

    private PlaybackResult SetPlaying(bool wantPlaying)
    {
        PlaybackResult read = TryGetState(out PlaybackState before);
        if (!read.Succeeded)
        {
            return read;
        }

        // Nothing to pause is already the state the caller asked for.
        if (!before.HasPlayer)
        {
            return wantPlaying
                ? NoPlayer()
                : PlaybackResult.Success("Nothing is playing.");
        }

        if (before.IsPlaying == wantPlaying)
        {
            return PlaybackResult.Success(wantPlaying ? "Already playing." : "Already paused.");
        }

        int code = bridge.SendCommand(wantPlaying ? CommandPlay : CommandPause);
        return code == MediaRemoteCodes.Ok
            ? WaitForPlaying(wantPlaying, before.BundleId)
            : FromCode(code);
    }

    private PlaybackResult SendWhenPlayerExists(int command)
    {
        PlaybackResult read = TryGetState(out PlaybackState state);
        if (!read.Succeeded)
        {
            return read;
        }

        if (!state.HasPlayer)
        {
            return NoPlayer();
        }

        int code = bridge.SendCommand(command);
        return code == MediaRemoteCodes.Ok
            ? PlaybackResult.Success("Command sent; the track change is not confirmed.")
            : FromCode(code);
    }

    /// <summary>
    /// Polls the real state until the player is (or is not) playing, or the
    /// confirmation timeout runs out.
    /// </summary>
    private PlaybackResult WaitForPlaying(bool expected, string? app)
    {
        Stopwatch clock = Stopwatch.StartNew();

        while (true)
        {
            Thread.Sleep(pollInterval);

            PlaybackResult read = TryGetState(out PlaybackState state);
            if (read.Succeeded && state.IsPlaying == expected)
            {
                return PlaybackResult.Success();
            }

            if (clock.Elapsed >= confirmTimeout)
            {
                string who = string.IsNullOrEmpty(app) ? "The now-playing app" : app;
                return PlaybackResult.Failure(
                    PlaybackStatus.NotConfirmed,
                    $"{who} did not {(expected ? "start playing" : "pause")} after the command was sent.");
            }
        }
    }

    private static PlaybackResult NoPlayer() =>
        PlaybackResult.Failure(
            PlaybackStatus.NoPlayer,
            "No app is registered as the now-playing app. Start something in a player first.");

    private static PlaybackResult FromCode(int code) => code switch
    {
        MediaRemoteCodes.Ok => PlaybackResult.Success(),
        MediaRemoteCodes.UnsupportedOs => PlaybackResult.Failure(
            PlaybackStatus.Unsupported,
            "Direct MediaRemote access is not available here: it needs macOS, and macOS 15.4 and later block it."),
        MediaRemoteCodes.LoadFailed => PlaybackResult.Failure(
            PlaybackStatus.Unavailable,
            "libSCADAHMI_macOS.dylib or the MediaRemote framework could not be loaded."),
        MediaRemoteCodes.SymbolMissing => PlaybackResult.Failure(
            PlaybackStatus.Unavailable,
            "A MediaRemote function this macOS version does not have was requested."),
        MediaRemoteCodes.Timeout => PlaybackResult.Failure(
            PlaybackStatus.Timeout,
            "MediaRemote did not answer in time."),
        MediaRemoteCodes.BadArgument => PlaybackResult.Failure(
            PlaybackStatus.InvalidArgument,
            "The native library rejected the request."),
        _ => PlaybackResult.Failure(
            PlaybackStatus.Failed,
            $"The native library failed with code {code}.")
    };

    private static PlaybackState Parse(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        return new PlaybackState(
            HasPlayer: ReadBool(root, "hasClient"),
            IsPlaying: ReadBool(root, "isPlaying"),
            Title: ReadString(root, "title"),
            Artist: ReadString(root, "artist"),
            Album: ReadString(root, "album"),
            BundleId: ReadString(root, "bundleId"),
            ElapsedSeconds: ReadNumber(root, "elapsed"),
            DurationSeconds: ReadNumber(root, "duration"),
            PlaybackRate: ReadNumber(root, "rate") ?? 0
        );
    }

    private static bool ReadBool(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.True;

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static double? ReadNumber(JsonElement root, string name) =>
        root.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : null;
}
