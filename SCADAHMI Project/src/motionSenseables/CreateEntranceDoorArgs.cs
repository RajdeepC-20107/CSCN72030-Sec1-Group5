namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating an EntranceDoor motion-senseable object.
/// </summary>
/// <param name="Opened">Whether the door starts open.</param>
public sealed record CreateEntranceDoorArgs(bool Opened = false);
