namespace SCADAHMI_API.Contracts.Requests.RemoveMotionSenseable;

/// <summary>
/// Request envelope for removing an existing motion-senseable object.
/// </summary>
public sealed record RemoveMotionSenseableRequest(
    string? RequestId,
    RemoveMotionSenseablePayload? Payload
) : ApiRequest(RequestId);
