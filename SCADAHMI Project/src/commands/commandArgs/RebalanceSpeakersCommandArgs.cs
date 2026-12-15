namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for rebalancing stereo speakers.
/// </summary>
/// <param name="Speakers">The speakers to rebalance.</param>
/// <param name="Targets">The positions to focus the sound on, for example the seats that are taken.</param>
public sealed record RebalanceSpeakersCommandArgs(
    List<StereoSpeaker> Speakers,
    List<Position3D> Targets
) : CommandArgs;
