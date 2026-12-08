namespace SCADAHMI_Project;

/// <summary>
/// Used where playback cannot be controlled (any operating system other than
/// macOS). Every request fails with <see cref="PlaybackStatus.Unsupported"/>
/// and says why, instead of pretending to work.
/// </summary>
/// <param name="reason">Why playback is unavailable here.</param>
public sealed class UnsupportedPlaybackController(string reason) : IPlaybackController
{
    private PlaybackResult Fail() =>
        PlaybackResult.Failure(PlaybackStatus.Unsupported, reason);

    public PlaybackResult Play() => Fail();

    public PlaybackResult Pause() => Fail();

    public PlaybackResult TogglePlayPause() => Fail();

    public PlaybackResult NextTrack() => Fail();

    public PlaybackResult PreviousTrack() => Fail();

    public PlaybackResult Seek(double positionSeconds) => Fail();

    public PlaybackResult TryGetState(out PlaybackState state)
    {
        state = PlaybackState.Empty;
        return Fail();
    }
}
