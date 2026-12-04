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
    /// <summary>
    /// Number of comma-separated fields every sample line must contain:
    /// timestamp, value, unit and status.
    /// </summary>
    private const int FIELD_COUNT = 4;

    /// <summary>
    /// Parsed samples of the data file, or null until the first read or after
    /// <see cref="Reset"/>.
    /// </summary>
    private List<Sample>? samples;

    /// <summary>
    /// Index of the sample the next <see cref="ReadNext"/> call returns.
    /// </summary>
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

    /// <summary>
    /// Reads and parses the whole file, skipping blank lines and lines starting
    /// with '#'. Throws if the file cannot be read or contains no samples.
    /// </summary>
    /// <param name="path">Path of the data file to load.</param>
    /// <returns>The parsed samples in file order.</returns>
    /// <exception cref="DataFileException">
    /// The file is missing, unreadable, empty or contains no samples.
    /// </exception>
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

    /// <summary>
    /// Parses and validates one non-blank, non-comment sample line.
    /// </summary>
    /// <param name="line">The trimmed line to parse.</param>
    /// <param name="path">Path of the file, used in error messages.</param>
    /// <param name="lineNumber">One-based line number, used in error messages.</param>
    /// <returns>The parsed sample.</returns>
    /// <exception cref="DataFileException">
    /// The line does not have four fields, or its timestamp, value or status is
    /// invalid.
    /// </exception>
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

    /// <summary>
    /// Creates the exception reported for a corrupt line, naming the file, the
    /// one-based line number and the reason.
    /// </summary>
    /// <param name="path">Path of the file containing the bad line.</param>
    /// <param name="lineNumber">One-based line number of the bad line.</param>
    /// <param name="reason">What is wrong with the line.</param>
    /// <returns>The exception to throw.</returns>
    private static DataFileException Corrupt(string path, int lineNumber, string reason) =>
        new($"Data file '{path}' is corrupt at line {lineNumber}: {reason}.");

    /// <summary>
    /// One parsed line of the data file.
    /// </summary>
    /// <param name="Timestamp">Timestamp from the first field.</param>
    /// <param name="Value">Value from the second field.</param>
    /// <param name="Unit">Unit from the third field.</param>
    /// <param name="Status">Status from the fourth field.</param>
    private readonly record struct Sample(
        DateTime Timestamp, double Value, string Unit, DeviceStatus Status
    );
}
