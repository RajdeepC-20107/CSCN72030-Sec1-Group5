namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// A playback controller that records what it was asked and answers with
/// whatever result the test configured.
/// </summary>
internal sealed class FakePlaybackController : IPlaybackController
{
    /// <summary>
    /// The names of the requests received, in order.
    /// </summary>
    public List<string> Calls { get; } = [];

    /// <summary>
    /// The position passed to the last Seek.
    /// </summary>
    public double? LastSeekPosition { get; private set; }

    /// <summary>
    /// What every request returns.
    /// </summary>
    public PlaybackResult Result { get; set; } = PlaybackResult.Success();

    /// <summary>
    /// The state returned by <see cref="TryGetState"/>.
    /// </summary>
    public PlaybackState State { get; set; } = PlaybackState.Empty;

    public PlaybackResult Play() => Record("Play");

    public PlaybackResult Pause() => Record("Pause");

    public PlaybackResult TogglePlayPause() => Record("TogglePlayPause");

    public PlaybackResult NextTrack() => Record("NextTrack");

    public PlaybackResult PreviousTrack() => Record("PreviousTrack");

    public PlaybackResult Seek(double positionSeconds)
    {
        LastSeekPosition = positionSeconds;
        return Record("Seek");
    }

    public PlaybackResult TryGetState(out PlaybackState state)
    {
        state = State;
        return Result;
    }

    private PlaybackResult Record(string call)
    {
        Calls.Add(call);
        return Result;
    }
}
