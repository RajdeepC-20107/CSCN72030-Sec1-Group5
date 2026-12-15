namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Sets whether the given entrance doors are open.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetEntranceDoorOpenRequest(
    string? RequestId,
    SetEntranceDoorOpenPayload Payload
) : ApiRequest(RequestId);

/// <param name="Doors">Map of entrance door GUID to open state.</param>
public sealed record SetEntranceDoorOpenPayload(
    Dictionary<Guid, bool> Doors
);
