namespace SCADAHMI_Project;

/// <summary>
/// The thin layer between <see cref="MediaRemotePlaybackController"/> and the
/// native library. Every method returns 0 on success or one of the negative
/// codes in <see cref="MediaRemoteCodes"/>. It exists so the controller's logic
/// can be tested without a Mac.
/// </summary>
public interface IMediaRemoteBridge
{
    /// <summary>Whether direct MediaRemote access can work on this machine.</summary>
    int GetStatus();

    /// <summary>Sends a MediaRemote command id (0 play, 1 pause, 2 toggle, 4 next, 5 previous).</summary>
    int SendCommand(int command);

    /// <summary>Sets the playback position.</summary>
    int SetElapsed(double seconds);

    /// <summary>Reads the now-playing state as a JSON object.</summary>
    int GetStateJson(out string? json);
}

/// <summary>
/// Result codes shared by the native library and the C# bridge.
/// Keep in sync with <c>MediaRemote.mm</c>.
/// </summary>
public static class MediaRemoteCodes
{
    public const int Ok = 0;
    public const int UnsupportedOs = -1;
    public const int LoadFailed = -2;
    public const int SymbolMissing = -3;
    public const int Timeout = -4;
    public const int BufferTooSmall = -5;
    public const int BadArgument = -6;
    public const int Failed = -7;
}
