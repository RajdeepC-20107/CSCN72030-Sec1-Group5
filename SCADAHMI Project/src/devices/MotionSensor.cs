namespace SCADAHMI_Project;

/// <summary>
/// The motion sensor. It is monitor-only: nothing on it is controlled.
/// <para>
/// A sensor observes individual <see cref="IMotionSenseable"/> objects, such
/// as seats and the entrance door, and raises <see cref="Sensed"/> when one
/// of them changes. It creates its own seats, one per seat it covers, and
/// copies the occupancy from its data file into them on every poll.
/// </para>
/// <para>
/// Data file value: seat occupancy, where bit 0 is seat 1, bit 1 is seat 2
/// and so on. For example 5 (binary 101) means seats 1 and 3 are occupied.
/// The value is only read at this boundary. Everything else works with the
/// seat objects.
/// </para>
/// </summary>
public sealed class MotionSensor : DataFileDevice
{
    /// <summary>
    /// How many seats a sensor covers when no count is given. It matches the
    /// bundled data file, whose largest value is 15 (four seats).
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
    private readonly List<Seat> seats = [];
    private readonly List<IMotionSenseable> observed = [];

    /// <summary>Parameterized constructor for a MotionSensor object.</summary>
    /// <param name="dataFilePath">The data file to read. Defaults to the bundled motion_sensor.csv.</param>
    /// <param name="seatCount">How many seats the sensor covers, from 0 to 62.</param>
    /// <exception cref="ArgumentOutOfRangeException">The seat count is below 0 or above 62.</exception>
    public MotionSensor(string? dataFilePath = null, int seatCount = DEFAULT_SEAT_COUNT)
        : base(dataFilePath ?? DataFilePaths.MotionSensor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seatCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seatCount, MAX_SEATS);

        for (int index = 0; index < seatCount; index++)
        {
            Seat seat = new(new Position3D(index * SEAT_SPACING, 0, 0));
            seats.Add(seat);
            Observe(seat);
        }
    }

    public override string Name { get; set; } = nameof(MotionSensor);

    /// <summary>
    /// Raised after an observed object changed. The argument is that object.
    /// It is raised while the sensor is being read, so handlers should be quick.
    /// </summary>
    public event EventHandler<IMotionSenseable>? Sensed;

    /// <summary>
    /// The seats this sensor created, in seat order: the first is seat 1.
    /// </summary>
    public IReadOnlyList<Seat> Seats
    {
        get
        {
            lock (observeGate)
            {
                return [.. seats];
            }
        }
    }

    /// <summary>
    /// Everything this sensor observes, including its own seats.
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
    /// Seat numbers (starting at 1) that are currently occupied (FR-004).
    /// </summary>
    public IReadOnlyList<int> OccupiedSeatNumbers
    {
        get
        {
            lock (observeGate)
            {
                return seats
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
