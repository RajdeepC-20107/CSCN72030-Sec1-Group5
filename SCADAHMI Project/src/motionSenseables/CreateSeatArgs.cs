namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating a Seat motion-senseable object.
/// </summary>
/// <param name="Position">Where the seat is in the theatre.</param>
public sealed record CreateSeatArgs(Position3D Position);
