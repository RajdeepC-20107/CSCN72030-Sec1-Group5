using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for Projector objects.
/// </summary>
public record ProjectorStateDto(
    Guid Guid,
    string Name,
    bool PowerOn,
    double Brightness,
    double TargetBrightness,
    double Focus,
    double KeystoneHorizontal,
    double KeystoneVertical,
    string Status,
    DeviceReadingDto? LastReading
) : DeviceStateDto(Guid, Name)
{
    public ProjectorStateDto(Projector device) :
        this(device.Guid, device.Name, device.PowerOn, device.Brightness,
        device.TargetBrightness,
        device.Focus, device.KeystoneHorizontal, device.KeystoneVertical,
        device.Status.ToString(), DeviceReadingDto.From(device.LastReading)) {}
}
