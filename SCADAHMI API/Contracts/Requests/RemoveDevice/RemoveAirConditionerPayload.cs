namespace SCADAHMI_API.Contracts.Requests.RemoveDevice;

/// <summary>
/// Remove device payload for AirConditioners.
/// </summary>
/// <param name="Guid"></param>
public sealed record RemoveAirConditionerPayload(
    Guid Guid
) : RemoveDevicePayload(Guid);
