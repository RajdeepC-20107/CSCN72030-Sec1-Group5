namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for setting the volume of stereo speakers.
/// </summary>
/// <param name="SpeakerVolumes">Each speaker with the volume asked for, in percent.</param>
public sealed record SetSpeakerVolumeCommandArgs(
    List<(StereoSpeaker, double)> SpeakerVolumes
) : CommandArgs;
