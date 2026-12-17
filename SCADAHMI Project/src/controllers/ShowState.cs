namespace SCADAHMI_Project;

/// <summary>
/// Whether the show is playing. This is the one place that owns the state:
/// the lights, the interrupt feature and the API all ask it, or listen to it,
/// instead of keeping their own copy.
/// </summary>
public sealed class ShowState
{
    /// <summary>
    /// The global ShowState singleton.
    /// </summary>
    public static ShowState Instance { get; } = new();

    private readonly Lock gate = new();
    private bool playing;

    /// <summary>
    /// Whether the show is playing.
    /// </summary>
    public bool Playing
    {
        get
        {
            lock (gate)
            {
                return playing;
            }
        }
    }

    /// <summary>
    /// Raised after the show started. Handlers run before <see cref="Start"/> returns.
    /// </summary>
    public event EventHandler? Started;

    /// <summary>
    /// Raised after the show ended. Handlers run before <see cref="End"/> returns.
    /// </summary>
    public event EventHandler? Ended;

    /// <summary>
    /// Starts the show. Starting a show that is already playing does nothing.
    /// </summary>
    /// <returns>False when the show was already playing.</returns>
    public bool Start()
    {
        lock (gate)
        {
            if (playing)
            {
                return false;
            }

            playing = true;
        }

        // Handlers run outside the lock so a handler that takes other locks
        // (the device gate, for example) can never wait on this one.
        Started?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Ends the show. Ending a show that is not playing does nothing.
    /// </summary>
    /// <returns>False when no show was playing.</returns>
    public bool End()
    {
        lock (gate)
        {
            if (!playing)
            {
                return false;
            }

            playing = false;
        }

        Ended?.Invoke(this, EventArgs.Empty);
        return true;
    }

}
