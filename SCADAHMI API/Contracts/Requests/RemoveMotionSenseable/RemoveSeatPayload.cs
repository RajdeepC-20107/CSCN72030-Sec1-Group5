namespace SCADAHMI_API.Contracts.Requests.RemoveMotionSenseable;

/// <summary>
/// Motion-senseable removal payload for seats.
/// </summary>
public sealed record RemoveSeatPayload(Guid Guid) : RemoveMotionSenseablePayload(Guid);
