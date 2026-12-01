using System.Text.Json.Serialization;
using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for Lights objects.
/// </summary>
/// <param name="Guid"></param>
/// <param name="Name"></param>
/// <param name="IsDimmed"></param>
/// <param name="MinimumBrightness"></param>
/// <param name="MaximumBrightness"></param>
/// <param name="Red"></param>
/// <param name="Green"></param>
/// <param name="Blue"></param>
/// <param name="Brightness">Current light level in percent, from the data file.</param>
/// <param name="TargetBrightness">The level asked for by the operator or the automatic lights.</param>
/// <param name="Status"></param>
/// <param name="LastReading"></param>
// The device-taking constructor makes the positional one ambiguous to
// System.Text.Json, so tell it which constructor to use.
[method: JsonConstructor]
public record LightsStateDto(
    Guid Guid,
    string Name,
    bool IsDimmed,
    ushort MinimumBrightness,
    ushort MaximumBrightness,
    byte Red,
    byte Green,
    byte Blue,
    double Brightness,
    double TargetBrightness,
    string Status,
    DeviceReadingDto? LastReading
) : DeviceStateDto(Guid, Name)
{
    public LightsStateDto(Lights device) :
        this(device.Guid, device.Name, device.IsDimmed,
        device.MinimumBrightness, device.MaximumBrightness,
        device.Red, device.Green, device.Blue, device.Brightness, device.TargetBrightness,
        device.Status.ToString(), DeviceReadingDto.From(device.LastReading)) {}
}
