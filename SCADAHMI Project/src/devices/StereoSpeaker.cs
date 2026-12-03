namespace SCADAHMI_Project;

/// <summary>
/// One speaker group (front left, center, surround or rear).
/// Data file value: output volume in percent (0-100).
/// </summary>
public sealed class StereoSpeaker : DataFileDevice
{
    /// <summary>
    /// The speaker groups in the theatre. Each group has its own data file.
    /// </summary>
    public enum SpeakerPosition
    {
        FrontLeft,
        Center,
        Surround,
        Rear
    }

    /// <summary>Parameterized constructor for a StereoSpeaker object.</summary>
    /// <param name="position">The speaker group this speaker belongs to.</param>
    /// <param name="dataFilePath">
    /// The data file to read. Defaults to the bundled file for the position.
    /// </param>
    public StereoSpeaker(SpeakerPosition position = SpeakerPosition.FrontLeft, string? dataFilePath = null)
        : base(dataFilePath ?? DataFilePaths.StereoSpeaker(position))
    {
        Position = position;
    }

    public override string Name { get; set; } = nameof(StereoSpeaker);

    /// <summary>
    /// The speaker group this speaker belongs to.
    /// </summary>
    public SpeakerPosition Position { get; }

    /// <summary>
    /// Output volume in percent. Held between 0 and <see cref="MaxVolume"/>.
    /// </summary>
    public double Volume
    {
        get;
        set => field = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>
    /// Highest volume the operator allows, in percent (FR-006).
    /// </summary>
    public double MaxVolume
    {
        get;
        set => field = Math.Clamp(value, 0, 100);
    } = 100;

    /// <summary>
    /// Left/right balance, from -1 (left) to 1 (right).
    /// </summary>
    public double Balance { get; set; }

    /// <summary>
    /// Gain of each equalizer band in dB.
    /// </summary>
    public double[] EqualizationBands { get; set; } = [0, 0, 0, 0, 0];

    protected override void OnSample(DeviceReading reading)
    {
        // The speaker is never driven above the operator's maximum.
        Volume = Math.Min(reading.Value, MaxVolume);
    }
}
