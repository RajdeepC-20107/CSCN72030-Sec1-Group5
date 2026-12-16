namespace SCADAHMI_Project;

/// <summary>
/// One speaker group (front left, center, surround or rear).
/// Data file value: output volume in percent (0-100).
/// </summary>
public sealed class StereoSpeaker : DataFileDevice
{
    /// <summary>Creates a speaker with the front left placement.</summary>
    public StereoSpeaker() : this(SpeakerPlacements.FrontLeft)
    {
    }

    /// <summary>Creates a speaker at a standard placement.</summary>
    /// <param name="placement">Where the speaker is and where it is aimed.</param>
    /// <param name="dataFilePath">
    /// The data file to read. Defaults to the bundled file for the placement.
    /// </param>
    public StereoSpeaker(SpeakerPlacement placement, string? dataFilePath = null)
        : this(placement.Position, placement.Focus, dataFilePath ?? DataFilePaths.StereoSpeaker(placement))
    {
    }

    /// <summary>Parameterized constructor for a StereoSpeaker object.</summary>
    /// <param name="position">Where the speaker is in the theatre.</param>
    /// <param name="focusPosition">The point the speaker's volume is focused on.</param>
    /// <param name="dataFilePath">
    /// The data file to read. Defaults to the front left bundled file.
    /// </param>
    public StereoSpeaker(Position3D position, Position3D focusPosition, string? dataFilePath = null)
        : base(dataFilePath ?? DataFilePaths.StereoSpeaker(SpeakerPlacements.FrontLeft))
    {
        Position = position;
        FocusPosition = focusPosition;
    }

    public override string Name { get; set; } = nameof(StereoSpeaker);

    /// <summary>
    /// Where the speaker is in the theatre.
    /// </summary>
    public Position3D Position { get; }

    /// <summary>
    /// The point the speaker's volume is focused on, for example the middle
    /// of the seats that are taken.
    /// </summary>
    public Position3D FocusPosition { get; set; }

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
