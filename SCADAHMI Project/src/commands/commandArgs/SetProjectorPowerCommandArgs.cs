namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for turning projectors on or off.
/// </summary>
/// <param name="ProjectorPower">Each projector with the power state to give it.</param>
public sealed record SetProjectorPowerCommandArgs(
    List<(Projector, bool)> ProjectorPower
) : CommandArgs;
