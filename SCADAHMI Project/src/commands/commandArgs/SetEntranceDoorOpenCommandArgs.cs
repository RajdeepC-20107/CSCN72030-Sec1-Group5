namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for setting whether entrance doors are open.
/// </summary>
/// <param name="DoorStates">Each door with its open state.</param>
public sealed record SetEntranceDoorOpenCommandArgs(
    List<(EntranceDoor Door, bool Opened)> DoorStates
) : CommandArgs;
