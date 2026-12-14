namespace SCADAHMI_Project;

/// <summary>
/// A seat in the theatre. A motion sensor observes whether someone sits on it.
/// </summary>
public sealed class Seat : IMotionSenseable
{
    private readonly Lock gate = new();
    private bool seatedOn;
    private long changeCount;

    /// <summary>Constructor for a Seat object.</summary>
    /// <param name="position">Where the seat is in the theatre.</param>
    public Seat(Position3D position)
    {
        Position = position;
    }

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
    /// Where the seat is in the theatre.
    /// </summary>
    public Position3D Position { get; }

    /// <summary>
    /// Whether someone is sitting on the seat. Setting the value it already
    /// has changes nothing and raises no event.
    /// </summary>
    public bool SeatedOn
    {
        get
        {
            lock (gate)
            {
                return seatedOn;
            }
        }
        set
        {
            lock (gate)
            {
                if (seatedOn == value)
                {
                    return;
                }

                seatedOn = value;
                changeCount++;
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public event EventHandler? Changed;
}
