namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for setting the brightness of projectors.
/// </summary>
/// <param name="ProjectorBrightness">Each projector with the brightness to give it, in percent.</param>
public sealed record SetProjectorBrightnessCommandArgs(
    List<(Projector, double)> ProjectorBrightness
) : CommandArgs;
