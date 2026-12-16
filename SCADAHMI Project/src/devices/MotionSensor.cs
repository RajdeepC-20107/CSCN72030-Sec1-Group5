namespace SCADAHMI_Project;

/// <summary>
/// The motion sensor. It is monitor-only: nothing on it is controlled.
/// <para>
/// A sensor observes individual <see cref="IMotionSenseable"/> objects, such
/// as seats and the entrance door, and raises <see cref="Sensed"/> when one
/// of them changes. Observed objects are assigned explicitly; the sensor does
/// not create seats.
/// </para>
/// <para>
/// Data file value: seat occupancy, where bit 0 is seat 1, bit 1 is seat 2
/// and so on. For example 5 (binary 101) means seats 1 and 3 are occupied.
/// The value is only read at this boundary and applied to observed seats in
/// observation order. Everything else works with the seat objects.
/// </para>
/// </summary>
public sealed class MotionSensor : DataFileDevice
{
    /// <summary>
    /// Default number of seats historically used by sample data.
    /// </summary>
    public const int DEFAULT_SEAT_COUNT = 4;

    /// <summary>
    /// The gap between neighbouring seats in the row a sensor creates, in
    /// the same units as <see cref="Position3D"/>.
    /// </summary>
    public const double SEAT_SPACING = 1;

    /// <summary>
    /// How many bits of a data file value can describe seats.
    /// </summary>
    private const int MAX_SEATS = 62;

    private readonly Lock observeGate = new();
    private readonly List<IMotionSenseable> observed = [];

    /// <summary>Parameterized constructor for a MotionSensor object.</summary>
    /// <param name="dataFilePath">The data file to read. Defaults to the bundled motion_sensor.csv.</param>
    public MotionSensor(string? dataFilePath = null)
        : base(dataFilePath ?? DataFilePaths.MotionSensor)
    {
    }

    public override string Name { get; set; } = nameof(MotionSensor);

    /// <summary>
    /// Raised after an observed object changed. The argument is that object.
    /// It is raised while the sensor is being read, so handlers should be quick.
    /// </summary>
    public event EventHandler<IMotionSenseable>? Sensed;

    /// <summary>
    /// Seats currently observed by this sensor, in observation order.
    /// </summary>
    public IReadOnlyList<Seat> Seats
    {
        get
        {
            lock (observeGate)
            {
                return observed.OfType<Seat>().ToList();
            }
        }
    }

    /// <summary>
    /// Everything this sensor observes.
    /// </summary>
    public IReadOnlyList<IMotionSenseable> Observed
    {
        get
        {
            lock (observeGate)
            {
                return [.. observed];
            }
        }
    }

    /// <summary>
    /// Observed seat numbers (starting at 1 in observation order) that are occupied.
    /// </summary>
    public IReadOnlyList<int> OccupiedSeatNumbers
    {
        get
        {
            lock (observeGate)
            {
                return observed
                    .OfType<Seat>()
                    .Select((seat, index) => (seat, number: index + 1))
                    .Where(pair => pair.seat.SeatedOn)
                    .Select(pair => pair.number)
                    .ToList();
            }
        }
    }

    /// <summary>
    /// Starts observing an object, so a change to it raises <see cref="Sensed"/>.
    /// Observing an object that is already observed does nothing.
    /// </summary>
    /// <param name="senseable">The object to observe.</param>
    /// <returns>False when the sensor already observed the object.</returns>
    public bool Observe(IMotionSenseable senseable)
    {
        lock (observeGate)
        {
            if (observed.Contains(senseable))
            {
                return false;
            }

            observed.Add(senseable);
        }

        senseable.Changed += OnSenseableChanged;
        return true;
    }

    /// <summary>
    /// Stops observing an object. Its own seats can be stopped too, and they
    /// then stay at their last state.
    /// </summary>
    /// <param name="senseable">The object to stop observing.</param>
    /// <returns>False when the sensor did not observe the object.</returns>
    public bool StopObserving(IMotionSenseable senseable)
    {
        lock (observeGate)
        {
            if (!observed.Remove(senseable))
            {
                return false;
            }
        }

        senseable.Changed -= OnSenseableChanged;
        return true;
    }

    protected override void OnSample(DeviceReading reading)
    {
        long mask = double.IsFinite(reading.Value) && reading.Value > 0
            ? (long)reading.Value
            : 0;

        IReadOnlyList<Seat> own = Seats;
        for (int index = 0; index < own.Count; index++)
        {
            own[index].SeatedOn = (mask & (1L << index)) != 0;
        }
    }

    private void OnSenseableChanged(object? sender, EventArgs e)
    {
        if (sender is IMotionSenseable senseable)
        {
            Sensed?.Invoke(this, senseable);
        }
    }
}
