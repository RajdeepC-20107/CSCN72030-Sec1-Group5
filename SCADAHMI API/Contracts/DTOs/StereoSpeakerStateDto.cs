using System.Text.Json.Serialization;
using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for StereoSpeaker objects.
/// </summary>
// The device-taking constructor makes the positional one ambiguous to
// System.Text.Json, so tell it which constructor to use.
[method: JsonConstructor]
public record StereoSpeakerStateDto(
    Guid Guid,
    string Name,
    Position3D Position,
    Position3D FocusPosition,
    double Volume,
    double MaxVolume,
    double Balance,
    double[] EqualizationBands,
    string Status,
    DeviceReadingDto? LastReading
) : DeviceStateDto(Guid, Name)
{
    public StereoSpeakerStateDto(StereoSpeaker device) :
        this(device.Guid, device.Name, device.Position, device.FocusPosition,
        device.Volume, device.MaxVolume, device.Balance,
        [.. device.EqualizationBands],
        device.Status.ToString(), DeviceReadingDto.From(device.LastReading)) {}
}
