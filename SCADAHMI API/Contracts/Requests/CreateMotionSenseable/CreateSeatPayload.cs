using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.Requests.CreateMotionSenseable;

/// <summary>
/// Motion-senseable creation payload for seats.
/// </summary>
/// <param name="Position">Where the seat is in the theatre.</param>
public sealed record CreateSeatPayload(Position3D Position) : CreateMotionSenseablePayload;
