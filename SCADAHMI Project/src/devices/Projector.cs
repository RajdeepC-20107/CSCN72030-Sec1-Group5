namespace SCADAHMI_Project;

/// <summary>
/// The projector.
/// Data file value: lamp brightness in percent (0-100).
/// </summary>
public sealed class Projector : DataFileDevice
{
    /// <param name="dataFilePath">The data file to read. Defaults to the bundled projector.csv.</param>
    public Projector(string? dataFilePath = null)
        : base(dataFilePath ?? DataFilePaths.Projector) { }

    public override string Name { get; set; } = nameof(Projector);

    /// <summary>
    /// Whether the projector is switched on (FR-003).
    /// </summary>
    public bool PowerOn { get; set; }

    /// <summary>
    /// Lamp brightness in percent (0-100).
    /// </summary>
    public double Brightness { get; set; }

    /// <summary>
    /// Lens focus (0-100).
    /// </summary>
    public double Focus { get; set; } = 50;

    /// <summary>
    /// Horizontal keystone correction in degrees.
    /// </summary>
    public double KeystoneHorizontal { get; set; }

    /// <summary>
    /// Vertical keystone correction in degrees.
    /// </summary>
    public double KeystoneVertical { get; set; }

    protected override void OnSample(DeviceReading reading)
    {
        Brightness = reading.Value;
    }
}
