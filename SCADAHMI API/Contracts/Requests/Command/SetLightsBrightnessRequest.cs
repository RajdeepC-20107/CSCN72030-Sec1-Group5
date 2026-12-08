namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Sets the level of the given lights.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetLightsBrightnessRequest(
    string? RequestId,
    SetLightsBrightnessPayload Payload
) : ApiRequest(RequestId);

/// <param name="Lights">Guids of the lights to change.</param>
/// <param name="Brightness">The level, from 0 to 100 percent.</param>
public sealed record SetLightsBrightnessPayload(
    HashSet<Guid> Lights,
    double Brightness
);
