namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating an AirConditioner device object.
/// </summary>
/// <param name="TargetTemperature">Temperature the operator asks for, in degrees Celsius.</param>
/// <param name="DataFilePath">The data file to read. Defaults to the bundled ac.csv.</param>
public record CreateAirConditionerArgs(
    double? TargetTemperature = null,
    string? DataFilePath = null
) : CreateDeviceArgs;
