namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for polling every data-file device once.
/// </summary>
/// <param name="Readings">
/// Receives one reading per polled device, in the order the devices were polled.
/// </param>
public sealed record PollDevicesCommandArgs(
    List<DeviceReading> Readings
) : CommandArgs
{
    public PollDevicesCommandArgs() : this([]) {}
}
