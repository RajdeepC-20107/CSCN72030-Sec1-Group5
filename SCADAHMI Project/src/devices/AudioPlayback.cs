namespace SCADAHMI_Project;

/// <summary>
/// The device that controls audio/video playback on the computer running the
/// hub. It forwards every request to an <see cref="IPlaybackController"/> and
/// hands back the real result, so callers can tell success from failure.
/// <para>
/// It is not part of the device snapshot sent to clients: its state is live
/// (what the player is doing right now), not registry state. Clients read it
/// from the dedicated playback state endpoint and push instead.
/// </para>
/// </summary>
public class AudioPlayback : Device
{
    private readonly IPlaybackController controller;

    /// <summary>
    /// Creates a playback device that controls this computer's now-playing app.
    /// </summary>
    public AudioPlayback() : this(PlaybackControllerFactory.CreateDefault())
    {
    }

    /// <summary>
    /// Creates a playback device on top of the given controller.
    /// </summary>
    /// <param name="controller">What actually carries out the requests.</param>
    public AudioPlayback(IPlaybackController controller)
    {
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
    }

    public override string Name { get; set; } = "AudioPlayback";

    public PlaybackResult Play() => controller.Play();

    public PlaybackResult Pause() => controller.Pause();

    public PlaybackResult TogglePlayPause() => controller.TogglePlayPause();

    public PlaybackResult NextTrack() => controller.NextTrack();

    public PlaybackResult PreviousTrack() => controller.PreviousTrack();

    public PlaybackResult Seek(double positionSeconds) => controller.Seek(positionSeconds);

    public PlaybackResult TryGetState(out PlaybackState state) => controller.TryGetState(out state);
}
