namespace SCADAHMI_Project;

/// <summary>
/// The entrance door of the theatre. A motion sensor observes whether it is open.
/// </summary>
public sealed class EntranceDoor : IMotionSenseable
{
    private readonly Lock gate = new();
    private bool opened;
    private long changeCount;

    /// <inheritdoc />
    public Guid Guid { get; } = Guid.NewGuid();

    /// <inheritdoc />
    public long ChangeCount
    {
        get
        {
            lock (gate)
            {
                return changeCount;
            }
        }
    }

    /// <summary>
    /// Whether the door is open. Setting the value it already has changes
    /// nothing and raises no event.
    /// </summary>
    public bool Opened
    {
        get
        {
            lock (gate)
            {
                return opened;
            }
        }
        set
        {
            lock (gate)
            {
                if (opened == value)
                {
                    return;
                }

                opened = value;
                changeCount++;
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public event EventHandler? Changed;
}
