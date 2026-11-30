namespace SCADAHMI_Project;

/// <summary>
/// Command that reads one sample from every subscribed data-file device.
/// A device that cannot be read is reported with status Fault and the
/// others carry on (NFR-006).
/// </summary>
public sealed class PollDevicesCommand
    : IDeviceCommand<PollDevicesCommandArgs>
{
    bool IDeviceCommand<PollDevicesCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        PollDevicesCommandArgs args
    ) {
        // Ordered so every poll visits the devices in the same order.
        IEnumerable<DataFileDevice> devices = deviceRegistry
            .GetDevicesOfType<DataFileDevice>()
            .OrderBy(d => d.Guid);

        bool changed = false;

        foreach(DataFileDevice device in devices)
        {
            DeviceReading reading;

            try
            {
                reading = device.Read();
            }
            catch (Exception e)
            {
                // Read should never throw, but one bad device must
                // never take the others down with it.
                reading = DeviceReading.Fault(device.Guid, e.Message);
            }

            args.Readings.Add(reading);
            changed = true;
        }

        return changed;
    }
}
