using System;

namespace SCADAHMI_Project;

/// <summary>
/// Command to set the name of a device.
/// </summary>
public sealed class RenameDeviceCommand
    : IDeviceCommand<RenameDeviceCommandArgs>
{
    public bool Execute(DeviceRegistry deviceRegistry, RenameDeviceCommandArgs args)
    {
        bool changed = false;

        foreach (var (guid, newName) in args.DeviceNames)
        {
            Device? device = deviceRegistry.GetDevice(guid);
            if (device is not null && device.Name != newName)
            {
                device.Name = newName;
                changed = true;
            }
        }

        return changed;
    }
}
