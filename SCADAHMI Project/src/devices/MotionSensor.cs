using System.Collections;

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
    /// Occupied seats as bits: index 0 is seat 1, index 1 is seat 2, and so
    /// on. Only bits up to the highest occupied seat are kept.
    /// </summary>
    public BitArray OccupiedSeats { get; private set; } = new(0);

    /// <summary>
    /// Seat numbers (starting at 1) that are currently occupied (FR-004).
    /// </summary>
    public IReadOnlyList<int> OccupiedSeatNumbers =>
        Enumerable.Range(0, OccupiedSeats.Length)
            .Where(index => OccupiedSeats[index])
            .Select(index => index + 1)
            .ToList();

    protected override void OnSample(DeviceReading reading)
    {
        OccupiedSeats = DecodeSeats(reading.Value);
    }

    /// <summary>
    /// Decodes a seat bit mask into a bit array, where bit 0 is seat 1.
    /// </summary>
    /// <param name="value">The data file value holding the seat mask.</param>
    /// <returns>
    /// The occupied seats, with unused high zero bits trimmed. A non-positive
    /// mask produces an empty array.
    /// </returns>
    private static BitArray DecodeSeats(double value)
    {
        long mask = (long)value;
        if (mask <= 0)
        {
            return new(0);
        }

        byte[] bytes = BitConverter.GetBytes(mask);
        if (!BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        BitArray seats = new(bytes);

        int length = seats.Length;
        while (length > 0 && !seats[length - 1])
        {
            length--;
        }

        seats.Length = length;
        return seats;
    }
}
