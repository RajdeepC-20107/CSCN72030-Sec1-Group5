namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Sets the brightness of the given projectors, which must be on.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetProjectorBrightnessRequest(
    string? RequestId,
    SetProjectorBrightnessPayload Payload
) : ApiRequest(RequestId);

/// <param name="Projectors">Guids of the projectors to change.</param>
/// <param name="Brightness">The brightness, from 0 to 100 percent.</param>
public sealed record SetProjectorBrightnessPayload(
    HashSet<Guid> Projectors,
    double Brightness
);
