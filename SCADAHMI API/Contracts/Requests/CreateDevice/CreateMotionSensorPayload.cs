namespace SCADAHMI_API.Contracts.Requests.CreateDevice;

/// <summary>
/// Device creation payload for MotionSensors.
/// </summary>
/// <param name="DataFilePath">Optional data file path. Defaults to the bundled motion sensor file.</param>
public sealed record CreateMotionSensorPayload(
    string? DataFilePath = null
) : CreateDevicePayload;
