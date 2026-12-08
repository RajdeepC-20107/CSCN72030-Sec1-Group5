namespace SCADAHMI_Project;

/// <summary>
/// Picks the playback controller that fits the current operating system.
/// </summary>
public static class PlaybackControllerFactory
{
    /// <summary>
    /// The MediaRemote controller on macOS; a controller that reports
    /// "unsupported" everywhere else.
    /// </summary>
    public static IPlaybackController CreateDefault() =>
        OperatingSystem.IsMacOS()
            ? new MediaRemotePlaybackController(new NativeMediaRemoteBridge())
            : new UnsupportedPlaybackController(
                "Playback control is only implemented for macOS.");
}
