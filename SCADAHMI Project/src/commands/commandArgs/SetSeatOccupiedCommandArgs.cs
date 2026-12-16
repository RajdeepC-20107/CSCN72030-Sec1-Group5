namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for setting whether seats are occupied.
/// </summary>
/// <param name="SeatOccupancies">Each seat with its occupied state.</param>
public sealed record SetSeatOccupiedCommandArgs(
    List<(Seat Seat, bool Occupied)> SeatOccupancies
) : CommandArgs;
