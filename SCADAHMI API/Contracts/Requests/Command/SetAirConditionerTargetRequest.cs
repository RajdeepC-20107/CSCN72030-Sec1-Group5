namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Sets the target temperature of the given air conditioners.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetAirConditionerTargetRequest(
    string? RequestId,
    SetAirConditionerTargetPayload Payload
) : ApiRequest(RequestId);

/// <param name="AirConditioners">Guids of the air conditioners to change.</param>
/// <param name="TargetTemperature">The target, from 16 to 30 degrees Celsius.</param>
public sealed record SetAirConditionerTargetPayload(
    HashSet<Guid> AirConditioners,
    double TargetTemperature
);
