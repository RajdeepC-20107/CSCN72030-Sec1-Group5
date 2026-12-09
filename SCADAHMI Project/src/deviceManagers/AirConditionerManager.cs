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
        // The command path refuses out-of-range targets; creation must too,
        // so a device can never start in a state no command can produce.
        if (args.TargetTemperature is double target
            && (!double.IsFinite(target)
                || target < AirConditioner.MIN_TARGET_TEMPERATURE
                || target > AirConditioner.MAX_TARGET_TEMPERATURE))
        {
            return null;
        }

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

    /// <summary>
    /// Publishes the setting of air conditioner target temperatures to the command bus.
    /// A target outside the allowed range is refused.
    /// </summary>
    /// <param name="targets">Each air conditioner with the target to give it, in degrees Celsius.</param>
    /// <param name="registry"></param>
    public static void SetTargetTemperature(
        List<(AirConditioner, double)> targets,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new SetAirConditionerTargetCommand(),
            new SetAirConditionerTargetCommandArgs(targets),
            registry
        );
    }
}
