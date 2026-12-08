namespace SCADAHMI_Project;

/// <summary>
/// What the now-playing app is doing right now.
/// </summary>
/// <param name="HasPlayer">Whether any app is registered as the now-playing app.</param>
/// <param name="IsPlaying">Whether that app is playing (not paused or stopped).</param>
/// <param name="Title">Track or video title, when the app reports one.</param>
/// <param name="Artist">Artist, when the app reports one.</param>
/// <param name="Album">Album, when the app reports one.</param>
/// <param name="BundleId">Bundle identifier of the now-playing app, for example com.apple.Music.</param>
/// <param name="ElapsedSeconds">Playback position at the moment the state was read.</param>
/// <param name="DurationSeconds">Length of the item, when known.</param>
/// <param name="PlaybackRate">1 for normal speed while playing, 0 while not playing.</param>
public sealed record PlaybackState(
    bool HasPlayer,
    bool IsPlaying,
    string? Title,
    string? Artist,
    string? Album,
    string? BundleId,
    double? ElapsedSeconds,
    double? DurationSeconds,
    double PlaybackRate
)
{
    /// <summary>
    /// The state used when nothing could be read.
    /// </summary>
    public static PlaybackState Empty { get; } =
        new(false, false, null, null, null, null, null, null, 0);
}
