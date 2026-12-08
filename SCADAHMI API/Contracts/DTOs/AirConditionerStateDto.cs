using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for AirConditioner objects.
/// </summary>
public record AirConditionerStateDto(
    Guid Guid,
    string Name,
    double Temperature,
    double TargetTemperature,
    string Mode,
    string Status,
    DeviceReadingDto? LastReading
) : DeviceStateDto(Guid, Name)
{
    public AirConditionerStateDto(AirConditioner device) :
        this(device.Guid, device.Name, device.Temperature,
        device.TargetTemperature, device.Mode,
        device.Status.ToString(), DeviceReadingDto.From(device.LastReading)) {}
}
