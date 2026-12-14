namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating a MotionSensor device object.
/// </summary>
/// <param name="DataFilePath">The data file to read. Defaults to the bundled motion_sensor.csv.</param>
/// <param name="SeatCount">How many seats the sensor covers. Defaults to <see cref="MotionSensor.DEFAULT_SEAT_COUNT"/>.</param>
public record CreateMotionSensorArgs(
    string? DataFilePath = null,
    int SeatCount = MotionSensor.DEFAULT_SEAT_COUNT
) : CreateDeviceArgs;
