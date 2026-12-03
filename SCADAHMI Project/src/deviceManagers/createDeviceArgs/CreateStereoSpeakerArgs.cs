namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating a StereoSpeaker device object.
/// </summary>
/// <param name="Position">The speaker group. Decides the default data file.</param>
/// <param name="MaxVolume">Highest volume the operator allows, in percent.</param>
/// <param name="DataFilePath">The data file to read. Defaults to the position's bundled file.</param>
public record CreateStereoSpeakerArgs(
    StereoSpeaker.SpeakerPosition Position,
    double? MaxVolume = null,
    string? DataFilePath = null
) : CreateDeviceArgs;
