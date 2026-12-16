namespace SCADAHMI_API.Contracts.Requests.CreateMotionSenseable;

/// <summary>
/// Request envelope for creating a new motion-senseable object.
/// </summary>
public sealed record CreateMotionSenseableRequest(
    string? RequestId,
    CreateMotionSenseablePayload? Payload
) : ApiRequest(RequestId);
