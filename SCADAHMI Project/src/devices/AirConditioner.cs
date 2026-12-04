namespace SCADAHMI_Project;

/// <summary>
/// The air conditioning unit and its temperature sensor.
/// Data file value: room temperature in degrees Celsius.
/// </summary>
public sealed class AirConditioner : DataFileDevice
{
    /// <summary>Parameterized constructor for an AirConditioner object.</summary>
    /// <param name="dataFilePath">The data file to read. Defaults to the bundled ac.csv.</param>
    public AirConditioner(string? dataFilePath = null)
        : base(dataFilePath ?? DataFilePaths.AirConditioner) { }

    public override string Name { get; set; } = nameof(AirConditioner);

    /// <summary>
    /// Measured room temperature in degrees Celsius.
    /// </summary>
    public double Temperature { get; set; }

    /// <summary>
    /// Temperature the operator has asked for, in degrees Celsius.
    /// </summary>
    /// <summary>
    /// The lowest target temperature the app may set, in degrees Celsius.
    /// </summary>
    public const double MIN_TARGET_TEMPERATURE = 16;

    /// <summary>
    /// The highest target temperature the app may set, in degrees Celsius.
    /// </summary>
    public const double MAX_TARGET_TEMPERATURE = 30;

    public double TargetTemperature { get; set; } = 21;

    /// <summary>
    /// Operating mode, e.g. "Cool", "Heat" or "Off".
    /// </summary>
    public string Mode { get; set; } = "Off";

    protected override void OnSample(DeviceReading reading)
    {
        Temperature = reading.Value;
    }
}
