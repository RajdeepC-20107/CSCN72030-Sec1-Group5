namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for setting the level of lights.
/// </summary>
/// <param name="LightBrightness">Each light with the level to give it, in percent.</param>
public sealed record SetLightsBrightnessCommandArgs(
    List<(Lights, double)> LightBrightness
) : CommandArgs;
