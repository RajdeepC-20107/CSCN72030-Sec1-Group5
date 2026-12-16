using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.Requests.CreateDevice;

/// <summary>
/// Device creation payload for MotionSensors.
/// </summary>
/// <param name="DataFilePath">Optional data file path. Defaults to the bundled motion sensor file.</param>
/// <param name="SeatCount">How many seats the sensor covers. Defaults to the sensor default.</param>
public sealed record CreateMotionSensorPayload(
    string? DataFilePath = null,
    int SeatCount = MotionSensor.DEFAULT_SEAT_COUNT
) : CreateDevicePayload;
