using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// What the player is doing right now. Used by the poll endpoint
/// (GET /api/playback) and the SignalR "playbackChanged" event.
/// </summary>
/// <param name="Status">
/// "Ok" when the state was read. Anything else (for example "Unsupported" or
/// "Unavailable") means playback control is not working, and the other fields are empty.
/// </param>
/// <param name="Error">Why the state could not be read; null when Status is "Ok".</param>
/// <param name="HasPlayer">Whether any app is registered as the now-playing app.</param>
/// <param name="IsPlaying">Whether it is playing.</param>
/// <param name="Title"></param>
/// <param name="Artist"></param>
/// <param name="Album"></param>
/// <param name="BundleId">Bundle identifier of the now-playing app.</param>
/// <param name="ElapsedSeconds">Position at the moment CapturedAt was taken.</param>
/// <param name="DurationSeconds"></param>
/// <param name="PlaybackRate">1 while playing, 0 otherwise.</param>
/// <param name="CapturedAt">When the server read this state.</param>
public sealed record PlaybackStateDto(
    string Status,
    string? Error,
    bool HasPlayer,
    bool IsPlaying,
    string? Title,
    string? Artist,
    string? Album,
    string? BundleId,
    double? ElapsedSeconds,
    double? DurationSeconds,
    double PlaybackRate,
    DateTimeOffset CapturedAt
)
{
    /// <summary>
    /// Maps a controller read to the wire DTO.
    /// </summary>
    public static PlaybackStateDto From(
        PlaybackResult result,
        PlaybackState state,
        DateTimeOffset capturedAt) =>
        new(
            result.Status.ToString(),
            result.Succeeded ? null : result.Message,
            state.HasPlayer,
            state.IsPlaying,
            state.Title,
            state.Artist,
            state.Album,
            state.BundleId,
            state.ElapsedSeconds,
            state.DurationSeconds,
            state.PlaybackRate,
            capturedAt
        );

    /// <summary>
    /// Whether a client that already has <paramref name="previous"/> would learn
    /// anything from this one. The moving position and the capture time are
    /// ignored, except that a position that jumped (a seek) counts.
    /// </summary>
    public bool DiffersFrom(PlaybackStateDto previous)
    {
        if (Status != previous.Status
            || Error != previous.Error
            || HasPlayer != previous.HasPlayer
            || IsPlaying != previous.IsPlaying
            || Title != previous.Title
            || Artist != previous.Artist
            || Album != previous.Album
            || BundleId != previous.BundleId
            || DurationSeconds != previous.DurationSeconds
            || PlaybackRate != previous.PlaybackRate)
        {
            return true;
        }

        if (previous.ElapsedSeconds is not double before || ElapsedSeconds is not double after)
        {
            return false;
        }

        double expected = before
            + (CapturedAt - previous.CapturedAt).TotalSeconds * previous.PlaybackRate;

        return Math.Abs(after - expected) > SeekJumpSeconds;
    }

    /// <summary>
    /// How far the position may drift from where it should be before it counts as a seek.
    /// </summary>
    private const double SeekJumpSeconds = 2.5;
}
