namespace SCADAHMI_Project;

/// <summary>
/// Collects what each playback device reported while a playback command ran.
/// Commands only return "did the registry change", so a caller that needs to
/// know whether playback actually worked passes one of these in the command
/// arguments and reads it after publishing. It is ignored when serialised for
/// the event log.
/// </summary>
public sealed class PlaybackOutcome
{
    private readonly Lock gate = new();
    private readonly List<(Guid Device, PlaybackResult Result)> results = [];

    /// <summary>
    /// Records one device's result. Called by the command.
    /// </summary>
    public void Add(Guid device, PlaybackResult result)
    {
        lock (gate)
        {
            results.Add((device, result));
        }
    }

    /// <summary>
    /// Every recorded result, in the order they arrived.
    /// </summary>
    public IReadOnlyList<(Guid Device, PlaybackResult Result)> Results
    {
        get
        {
            lock (gate)
            {
                return [.. results];
            }
        }
    }

    /// <summary>
    /// The first failure, or null when everything succeeded (or nothing ran).
    /// </summary>
    public PlaybackResult? FirstFailure
    {
        get
        {
            lock (gate)
            {
                foreach ((Guid _, PlaybackResult result) in results)
                {
                    if (!result.Succeeded)
                    {
                        return result;
                    }
                }

                return null;
            }
        }
    }
}
