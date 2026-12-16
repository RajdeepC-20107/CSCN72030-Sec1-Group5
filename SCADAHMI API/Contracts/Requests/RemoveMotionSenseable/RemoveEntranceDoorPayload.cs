namespace SCADAHMI_API.Contracts.Requests.RemoveMotionSenseable;

/// <summary>
/// Motion-senseable removal payload for entrance doors.
/// </summary>
public sealed record RemoveEntranceDoorPayload(Guid Guid) : RemoveMotionSenseablePayload(Guid);
