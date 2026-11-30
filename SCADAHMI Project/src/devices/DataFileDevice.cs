namespace SCADAHMI_Project;

/// <summary>
/// Abstract class for devices whose readings come from a looped data file
/// instead of real hardware. Each call to <see cref="Read"/> takes the next
/// line of the file, and a missing or corrupt file becomes a Fault reading
/// instead of an exception (NFR-006).
/// <para>
/// Devices are polled by publishing <see cref="PollDevicesCommand"/> to the
/// <see cref="CommandBus"/>, which <see cref="DevicePoller"/> does at a fixed interval.
/// </para>
/// </summary>
public abstract class DataFileDevice : Device
{
    private readonly DataFileReader reader;

    /// <summary>
    /// Serializes reads so a device is never read twice at once.
    /// </summary>
    private readonly Lock readGate = new();

    /// <param name="dataFilePath">Path of this device's own data file.</param>
    protected DataFileDevice(string dataFilePath)
    {
        reader = new DataFileReader(dataFilePath);
    }

    /// <summary>
    /// Path of the data file this device loops over.
    /// </summary>
    public string DataFilePath => reader.FilePath;

    /// <summary>
    /// Status of the most recent reading. Ok before the first poll.
    /// </summary>
    public DeviceStatus Status { get; private set; } = DeviceStatus.Ok;

    /// <summary>
    /// The most recent reading, or null before the first poll.
    /// </summary>
    public DeviceReading? LastReading { get; private set; }

    /// <summary>
    /// Reads the next line of the data file. Never throws: a file problem
    /// is reported as a reading with status Fault, and the file is tried
    /// again from line 1 on the next poll.
    /// This is called via the PollDevicesCommand.Execute() method.
    /// </summary>
    /// <returns>The reading for this poll.</returns>
    public DeviceReading Read()
    {
        lock (readGate)
        {
            DeviceReading reading;

            try
            {
                reading = reader.ReadNext(Guid);
            }
            catch (DataFileException e)
            {
                reader.Reset();
                reading = DeviceReading.Fault(Guid, e.Message);
            }

            Status = reading.Status;
            LastReading = reading;

            if (reading.Status == DeviceStatus.Ok)
            {
                OnSample(reading);
            }

            return reading;
        }
    }

    /// <summary>
    /// Called with every Ok reading so the device can copy the sampled
    /// value into its own property (volume, temperature, ...).
    /// A non-Ok reading keeps the last good value.
    /// </summary>
    /// <param name="reading"></param>
    protected abstract void OnSample(DeviceReading reading);
}
