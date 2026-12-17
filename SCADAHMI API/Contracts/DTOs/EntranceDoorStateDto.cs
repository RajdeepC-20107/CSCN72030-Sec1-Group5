using System.Text.Json.Serialization;
using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for EntranceDoor objects.
/// </summary>
[method: JsonConstructor]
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
