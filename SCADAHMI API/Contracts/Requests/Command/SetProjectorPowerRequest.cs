namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Turns the given projectors on or off.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetProjectorPowerRequest(
    string? RequestId,
    SetProjectorPowerPayload Payload
) : ApiRequest(RequestId);

/// <param name="Projectors">Guids of the projectors to change.</param>
/// <param name="PowerOn">True to turn them on, false to turn them off.</param>
public sealed record SetProjectorPowerPayload(
    HashSet<Guid> Projectors,
    bool PowerOn
);
