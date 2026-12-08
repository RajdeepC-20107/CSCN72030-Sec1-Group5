namespace SCADAHMI_Project;

/// <summary>
/// Makes managing MotionSensor devices easy by providing methods for them.
/// Device managers only subscribe/unsubscribe devices and publish commands.
/// </summary>
public class MotionSensorManager : IDeviceManager<MotionSensor, CreateMotionSensorArgs>
{
    private MotionSensorManager() {}

    public static MotionSensor? CreateDevice(CreateMotionSensorArgs args, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        MotionSensor device = new(args.DataFilePath);
        bool success = registry.Subscribe(device);
        return (success) ? device : null;
    }

    public static MotionSensor? GetDevice(Guid guid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.GetDeviceOfType<MotionSensor>(guid);
    }

    public static bool RemoveDevice(MotionSensor device, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.Unsubscribe(device);
    }

    public static bool RemoveDevice(Guid deviceGuid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        MotionSensor? device = GetDevice(deviceGuid, registry);
        if(device is null)
        {
            return false;
        }

        return registry.Unsubscribe(device);
    }
}
