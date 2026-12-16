namespace SCADAHMI_API.Contracts.Requests.CreateMotionSenseable;

/// <summary>
/// Motion-senseable creation payload for entrance doors.
/// </summary>
/// <param name="Opened">Whether the door starts open.</param>
public sealed record CreateEntranceDoorPayload(bool Opened = false) : CreateMotionSenseablePayload;
