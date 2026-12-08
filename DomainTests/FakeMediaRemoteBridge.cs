namespace UnitTests;

using System.Text.Json;
using SCADAHMI_Project;

/// <summary>
/// A stand-in for the native MediaRemote library. It keeps a tiny player:
/// commands change its state the way a real player would, unless a test
/// turns that off to simulate a player that ignores commands.
/// </summary>
internal sealed class FakeMediaRemoteBridge : IMediaRemoteBridge
{
    /// <summary>
    /// Whether any app is registered as the now-playing app.
    /// </summary>
    public bool HasPlayer { get; set; } = true;

    public bool IsPlaying { get; set; }

    public string? Title { get; set; } = "Test Song";

    public string? BundleId { get; set; } = "com.example.Player";

    /// <summary>
    /// When false, commands are accepted but the player does not change.
    /// </summary>
    public bool PlayerObeys { get; set; } = true;

    /// <summary>
    /// The code returned by every call; anything other than 0 simulates a native failure.
    /// </summary>
    public int Code { get; set; } = MediaRemoteCodes.Ok;

    /// <summary>
    /// The command ids sent, in order.
    /// </summary>
    public List<int> SentCommands { get; } = [];

    public double? LastElapsed { get; private set; }

    public int GetStatus() => Code;

    public int SendCommand(int command)
    {
        if (Code != MediaRemoteCodes.Ok)
        {
            return Code;
        }

        SentCommands.Add(command);

        if (PlayerObeys)
        {
            IsPlaying = command switch
            {
                0 => true,
                1 => false,
                2 => !IsPlaying,
                _ => IsPlaying
            };
        }

        return MediaRemoteCodes.Ok;
    }

    public int SetElapsed(double seconds)
    {
        if (Code != MediaRemoteCodes.Ok)
        {
            return Code;
        }

        LastElapsed = seconds;
        return MediaRemoteCodes.Ok;
    }

    public int GetStateJson(out string? json)
    {
        if (Code != MediaRemoteCodes.Ok)
        {
            json = null;
            return Code;
        }

        json = JsonSerializer.Serialize(new
        {
            hasClient = HasPlayer,
            isPlaying = HasPlayer && IsPlaying,
            title = HasPlayer ? Title : null,
            artist = (string?)null,
            album = (string?)null,
            bundleId = HasPlayer ? BundleId : null,
            elapsed = 12.5,
            duration = 200.0,
            rate = HasPlayer && IsPlaying ? 1.0 : 0.0
        });

        return MediaRemoteCodes.Ok;
    }
}
