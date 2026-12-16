namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating a StereoSpeaker device object.
/// </summary>
/// <param name="Position">Where the speaker is in the theatre.</param>
/// <param name="FocusPosition">The point the speaker's volume is focused on.</param>
/// <param name="MaxVolume">Highest volume the operator allows, in percent.</param>
/// <param name="DataFilePath">The data file to read. Defaults to the front left bundled file.</param>
public record CreateStereoSpeakerArgs(
    Position3D Position,
    Position3D FocusPosition,
    double? MaxVolume = null,
    string? DataFilePath = null
) : CreateDeviceArgs
{
    /// <summary>
    /// Creates arguments for a standard placement, with the placement's
    /// bundled data file unless another one is given.
    /// </summary>
    /// <param name="placement">The placement to use.</param>
    /// <param name="MaxVolume">Highest volume the operator allows, in percent.</param>
    /// <param name="DataFilePath">The data file to read. Defaults to the placement's bundled file.</param>
    public CreateStereoSpeakerArgs(SpeakerPlacement placement, double? MaxVolume = null, string? DataFilePath = null)
        : this(placement.Position, placement.Focus, MaxVolume, DataFilePath ?? DataFilePaths.StereoSpeaker(placement))
    {
    }
}
