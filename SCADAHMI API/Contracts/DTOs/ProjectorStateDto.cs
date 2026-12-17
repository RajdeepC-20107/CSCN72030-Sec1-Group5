using System.Text.Json.Serialization;
using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for Projector objects.
/// </summary>
// The device-taking constructor makes the positional one ambiguous to
// System.Text.Json, so tell it which constructor to use.
[method: JsonConstructor]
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
