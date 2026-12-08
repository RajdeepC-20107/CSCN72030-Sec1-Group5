namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for setting the maximum volume of stereo speakers.
/// </summary>
/// <param name="SpeakerMaxVolumes">Each speaker with the maximum volume to give it, in percent.</param>
public sealed record SetSpeakerMaxVolumeCommandArgs(
    List<(StereoSpeaker, double)> SpeakerMaxVolumes
) : CommandArgs;
