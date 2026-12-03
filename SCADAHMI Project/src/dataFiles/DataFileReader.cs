using System.Globalization;
using System.Text;

namespace SCADAHMI_Project;

/// <summary>
/// Reads one device's simulated data file and hands back one sample per
/// call, looping to the first line after the last one (REQ-SYS-010).
/// <para>
/// File format: ASCII text, one sample per line, four comma-separated fields.
/// <code>
/// Timestamp,Value,Unit,Status
/// 2026-11-16T19:00:00,35.0,%,Ok
/// </code>
/// Timestamp: ISO 8601 date and time (yyyy-MM-ddTHH:mm:ss).
/// Value: number, '.' as the decimal separator.
/// Unit: free text without commas (may be empty).
/// Status: Ok | Fault | NoPower | Disconnected.
/// </para>
/// <para>
/// Blank lines and lines starting with '#' are ignored, so a file can carry
/// comments. Any other line that does not parse makes the whole file corrupt.
/// </para>
/// </summary>
public sealed class DataFileReader
{
    private const int FIELD_COUNT = 4;

    private List<Sample>? samples;
    private int nextIndex;

    /// <summary>
    /// Creates a reader over a data file. The file is not opened until the first read.
    /// </summary>
    /// <param name="filePath">Path of the data file to read.</param>
    public DataFileReader(string filePath)
    {
        FilePath = filePath;
    }

    /// <summary>
    /// Path of the data file this reader loops over.
    /// </summary>
    public string FilePath { get; }

    /// <summary>
    /// Returns the next sample in file order as a DeviceReading for the
    /// given device, wrapping to line 1 after the last line.
    /// </summary>
    /// <param name="deviceGuid">The device the reading is reported for.</param>
    /// <returns>The next reading in the file.</returns>
    /// <exception cref="DataFileException">
    /// The file is missing, unreadable, empty or corrupt. The file is loaded
    /// again on the next call, so the reader recovers once the file is fixed.
    /// </exception>
    public DeviceReading ReadNext(Guid deviceGuid)
    {
        samples ??= Load(FilePath);

        Sample sample = samples[nextIndex];
        nextIndex = (nextIndex + 1) % samples.Count;

        return new DeviceReading(
            deviceGuid, sample.Timestamp, sample.Value, sample.Unit, sample.Status
        );
    }

    /// <summary>
    /// Forgets the loaded samples and the position, so the next read loads
    /// the file again and starts from line 1.
    /// </summary>
    public void Reset()
    {
        samples = null;
        nextIndex = 0;
    }

    private static List<Sample> Load(string path)
    {
        string[] lines;

        try
        {
            lines = File.ReadAllLines(path, Encoding.ASCII);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // FileNotFoundException and DirectoryNotFoundException are IOExceptions.
            throw new DataFileException($"Cannot read data file '{path}': {e.Message}", e);
        }

        List<Sample> loaded = [];

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            loaded.Add(ParseLine(line, path, lineNumber: i + 1));
        }

        if (loaded.Count == 0)
        {
            throw new DataFileException($"Data file '{path}' contains no samples.");
        }

        return loaded;
    }

    private static Sample ParseLine(string line, string path, int lineNumber)
    {
        string[] fields = line.Split(',');

        if (fields.Length != FIELD_COUNT)
        {
            throw Corrupt(path, lineNumber, $"expected {FIELD_COUNT} fields but found {fields.Length}");
        }

        if (!DateTime.TryParse(
                fields[0].Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime timestamp))
        {
            throw Corrupt(path, lineNumber, $"'{fields[0]}' is not a timestamp");
        }

        if (!double.TryParse(
                fields[1].Trim(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double value)
            || !double.IsFinite(value))
        {
            throw Corrupt(path, lineNumber, $"'{fields[1]}' is not a number");
        }

        string statusText = fields[3].Trim();

        // Enum.TryParse also accepts numbers ("7"), so check the name is defined.
        if (statusText.Length == 0
            || char.IsAsciiDigit(statusText[0])
            || !Enum.TryParse(statusText, ignoreCase: true, out DeviceStatus status)
            || !Enum.IsDefined(status))
        {
            throw Corrupt(path, lineNumber, $"'{fields[3]}' is not a device status");
        }

        return new Sample(timestamp, value, fields[2].Trim(), status);
    }

    private static DataFileException Corrupt(string path, int lineNumber, string reason) =>
        new($"Data file '{path}' is corrupt at line {lineNumber}: {reason}.");

    /// <summary>
    /// One parsed line of the data file.
    /// </summary>
    private readonly record struct Sample(
        DateTime Timestamp, double Value, string Unit, DeviceStatus Status
    );
}
