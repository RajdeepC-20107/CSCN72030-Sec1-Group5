using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for MotionSensor objects.
/// </summary>
public record MotionSensorStateDto(
    Guid Guid,
    string Name,
    IReadOnlyList<int> OccupiedSeats,
    string Status,
    DeviceReadingDto? LastReading
) : DeviceStateDto(Guid, Name)
{
    public MotionSensorStateDto(MotionSensor device) :
        this(device.Guid, device.Name, device.OccupiedSeatNumbers,
        device.Status.ToString(), DeviceReadingDto.From(device.LastReading)) {}
}
