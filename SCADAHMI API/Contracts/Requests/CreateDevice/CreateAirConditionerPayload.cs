namespace SCADAHMI_API.Contracts.Requests.CreateDevice;

/// <summary>
/// Device creation payload for AirConditioners.
/// </summary>
/// <param name="TargetTemperature"></param>
public sealed record CreateAirConditionerPayload(
    double? TargetTemperature
) : CreateDevicePayload;
