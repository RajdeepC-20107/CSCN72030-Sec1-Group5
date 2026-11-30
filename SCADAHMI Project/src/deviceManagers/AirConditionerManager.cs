namespace SCADAHMI_Project;

/// <summary>
/// Makes managing AirConditioner devices easy by providing methods for them.
/// Device managers only subscribe/unsubscribe devices and publish commands.
/// </summary>
public class AirConditionerManager : IDeviceManager<AirConditioner, CreateAirConditionerArgs>
{
    private AirConditionerManager() {}

    public static AirConditioner? CreateDevice(CreateAirConditionerArgs args, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        AirConditioner device = new(args.DataFilePath);
        device.TargetTemperature = args.TargetTemperature ?? device.TargetTemperature;
        bool success = registry.Subscribe(device);
        return (success) ? device : null;
    }

    public static AirConditioner? GetDevice(Guid guid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.GetDeviceOfType<AirConditioner>(guid);
    }

    public static bool RemoveDevice(AirConditioner device, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.Unsubscribe(device);
    }

    public static bool RemoveDevice(Guid deviceGuid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        AirConditioner? device = GetDevice(deviceGuid, registry);
        if(device is null)
        {
            return false;
        }

        return registry.Unsubscribe(device);
    }
}
