using System.Text.Json.Serialization;
using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for MotionSensor objects.
/// </summary>
// The device-taking constructor makes the positional one ambiguous to
// System.Text.Json, so tell it which constructor to use.
[method: JsonConstructor]
public record MotionSensorStateDto(
    Guid Guid,
    string Name,
    IReadOnlyList<int> OccupiedSeats,
    IReadOnlyList<Guid> ObservedSenseables,
    string Status,
    DeviceReadingDto? LastReading
) : DeviceStateDto(Guid, Name)
{
    public MotionSensorStateDto(MotionSensor device) :
        this(device.Guid, device.Name, device.OccupiedSeatNumbers,
        device.Observed.Select(s => s.Guid).ToList(),
        device.Status.ToString(), DeviceReadingDto.From(device.LastReading)) {}
}
