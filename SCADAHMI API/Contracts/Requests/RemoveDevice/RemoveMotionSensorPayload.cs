namespace SCADAHMI_API.Contracts.Requests.RemoveDevice;

/// <summary>
/// Remove device payload for MotionSensors.
/// </summary>
/// <param name="Guid"></param>
public sealed record RemoveMotionSensorPayload(
    Guid Guid
) : RemoveDevicePayload(Guid);
