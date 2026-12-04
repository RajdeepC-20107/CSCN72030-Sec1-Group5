namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for setting the target temperature of air conditioners.
/// </summary>
/// <param name="Targets">Each air conditioner with the target to give it, in degrees Celsius.</param>
public sealed record SetAirConditionerTargetCommandArgs(
    List<(AirConditioner, double)> Targets
) : CommandArgs;
