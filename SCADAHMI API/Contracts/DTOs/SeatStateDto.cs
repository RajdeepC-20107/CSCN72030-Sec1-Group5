using System.Text.Json.Serialization;
using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for Seat objects.
/// </summary>
[method: JsonConstructor]
public sealed record SeatStateDto(
    Guid Guid,
    Position3D Position,
    bool SeatedOn,
    long ChangeCount
) : MotionSenseableStateDto(Guid)
{
    public SeatStateDto(Seat seat)
        : this(seat.Guid, seat.Position, seat.SeatedOn, seat.ChangeCount)
    {
    }
}
