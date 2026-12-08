namespace SCADAHMI_Project;

/// <summary>
/// The result of one playback request.
/// </summary>
/// <param name="Status">What happened.</param>
/// <param name="Message">A human-readable explanation, mainly for failures.</param>
public sealed record PlaybackResult(PlaybackStatus Status, string? Message = null)
{
    /// <summary>
    /// True when the request did what was asked.
    /// </summary>
    public bool Succeeded => Status == PlaybackStatus.Ok;

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    public static PlaybackResult Success(string? message = null) =>
        new(PlaybackStatus.Ok, message);

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    public static PlaybackResult Failure(PlaybackStatus status, string message) =>
        new(status, message);
}
