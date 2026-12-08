namespace SCADAHMI_Project;

/// <summary>
/// Controls whatever app the operating system considers the now-playing app.
/// Play and Pause are explicit, so repeating one is harmless; there is no
/// guessing based on a toggle. Nothing here sends keyboard or media-key events.
/// </summary>
public interface IPlaybackController
{
    /// <summary>Starts playback. Succeeds without sending anything if already playing.</summary>
    PlaybackResult Play();

    /// <summary>Pauses playback. Succeeds without sending anything if already paused or nothing is playing.</summary>
    PlaybackResult Pause();

    /// <summary>Flips between playing and paused.</summary>
    PlaybackResult TogglePlayPause();

    /// <summary>Skips to the next track. The track change itself is not confirmed.</summary>
    PlaybackResult NextTrack();

    /// <summary>Goes back to the previous track. The track change itself is not confirmed.</summary>
    PlaybackResult PreviousTrack();

    /// <summary>Moves the playback position. Not every app honours this.</summary>
    PlaybackResult Seek(double positionSeconds);

    /// <summary>
    /// Reads the current state.
    /// </summary>
    /// <param name="state">The state, or <see cref="PlaybackState.Empty"/> when it could not be read.</param>
    /// <returns>Whether the state could be read, and why not when it could not.</returns>
    PlaybackResult TryGetState(out PlaybackState state);
}
