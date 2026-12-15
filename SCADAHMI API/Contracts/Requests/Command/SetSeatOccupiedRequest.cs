namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Sets whether the given seats are occupied.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetSeatOccupiedRequest(
    string? RequestId,
    SetSeatOccupiedPayload Payload
) : ApiRequest(RequestId);

/// <param name="Seats">Map of seat GUID to occupied state.</param>
public sealed record SetSeatOccupiedPayload(
    Dictionary<Guid, bool> Seats
);
