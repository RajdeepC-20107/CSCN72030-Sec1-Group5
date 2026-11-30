namespace SCADAHMI_Project;

/// <summary>
/// Makes managing Projector devices easy by providing methods for them.
/// Device managers only subscribe/unsubscribe devices and publish commands.
/// </summary>
public class ProjectorManager : IDeviceManager<Projector, CreateProjectorArgs>
{
    private ProjectorManager() {}

    public static Projector? CreateDevice(CreateProjectorArgs args, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        Projector device = new(args.DataFilePath);
        bool success = registry.Subscribe(device);
        return (success) ? device : null;
    }

    public static Projector? GetDevice(Guid guid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.GetDeviceOfType<Projector>(guid);
    }

    public static bool RemoveDevice(Projector device, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.Unsubscribe(device);
    }

    public static bool RemoveDevice(Guid deviceGuid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        Projector? device = GetDevice(deviceGuid, registry);
        if(device is null)
        {
            return false;
        }

        return registry.Unsubscribe(device);
    }
}
