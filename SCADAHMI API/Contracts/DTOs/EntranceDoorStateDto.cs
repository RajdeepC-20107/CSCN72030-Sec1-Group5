using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for EntranceDoor objects.
/// </summary>
public sealed record EntranceDoorStateDto(
    Guid Guid,
    bool Opened,
    long ChangeCount
) : MotionSenseableStateDto(Guid)
{
    public EntranceDoorStateDto(EntranceDoor door)
        : this(door.Guid, door.Opened, door.ChangeCount)
    {
    }
}
