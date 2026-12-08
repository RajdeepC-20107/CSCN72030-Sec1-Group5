namespace SCADAHMI_Project;

/// <summary>
/// The projector.
/// Data file value: lamp brightness in percent (0-100).
/// </summary>
public sealed class Projector : DataFileDevice
{
    /// <summary>Parameterized constructor for a Projector object.</summary>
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
    /// The brightness the operator asked for, from 0 to 100 percent.
    /// <see cref="Brightness"/> is what the projector reports back, which
    /// the data file drives in this simulation.
    /// </summary>
    public double TargetBrightness
    {
        get;
        set => field = Math.Clamp(value, MIN_BRIGHTNESS, MAX_BRIGHTNESS);
    } = 80;

    public const double MIN_BRIGHTNESS = 0;

    public const double MAX_BRIGHTNESS = 100;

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
