namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating a MotionSensor device object.
/// </summary>
/// <param name="DataFilePath">The data file to read. Defaults to the bundled motion_sensor.csv.</param>
public record CreateMotionSensorArgs(
    string? DataFilePath = null
) : CreateDeviceArgs;
