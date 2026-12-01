namespace SCADAHMI_Project;

/// <summary>
/// The seat motion sensor. It is monitor-only: nothing on it is controlled.
/// Data file value: seat occupancy as a bit mask, where bit 0 is seat 1,
/// bit 1 is seat 2 and so on. For example 5 (binary 101) means seats 1
/// and 3 are occupied.
/// </summary>
public sealed class MotionSensor : DataFileDevice
{
    /// <summary>Parameterized constructor for a MotionSensor object.</summary>
    /// <param name="dataFilePath">The data file to read. Defaults to the bundled motion_sensor.csv.</param>
    public MotionSensor(string? dataFilePath = null)
        : base(dataFilePath ?? DataFilePaths.MotionSensor) { }

    public override string Name { get; set; } = nameof(MotionSensor);

    /// <summary>
    /// Seat numbers (starting at 1) that are currently occupied (FR-004).
    /// </summary>
    public IReadOnlyList<int> OccupiedSeats { get; private set; } = [];

    protected override void OnSample(DeviceReading reading)
    {
        long mask = (long)reading.Value;
        List<int> seats = [];

        for (int seat = 1; mask > 0; seat++, mask >>= 1)
        {
            if ((mask & 1) == 1)
            {
                seats.Add(seat);
            }
        }

        OccupiedSeats = seats;
    }
}
