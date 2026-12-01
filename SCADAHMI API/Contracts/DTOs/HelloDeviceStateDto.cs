using System.Text.Json.Serialization;
using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for HelloDevice objects.
/// </summary>
/// <param name="Guid"></param>
/// <param name="Name"></param>
/// <param name="Message"></param>
// The device-taking constructor makes the positional one ambiguous to
// System.Text.Json, so tell it which constructor to use.
[method: JsonConstructor]
public record HelloDeviceStateDto(
    Guid Guid,
    string Name,
    string Message
) : DeviceStateDto(Guid, Name)
{
    public HelloDeviceStateDto(HelloDevice device)
        : this(device.Guid, device.Name, device.Message) {}
}