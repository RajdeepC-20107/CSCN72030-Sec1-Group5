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

    /// <summary>
    /// Publishes the turning on or off of projectors to the command bus.
    /// </summary>
    /// <param name="projectorPower">Each projector with the power state to give it.</param>
    /// <param name="registry"></param>
    public static void SetPower(
        List<(Projector, bool)> projectorPower,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new SetProjectorPowerCommand(),
            new SetProjectorPowerCommandArgs(projectorPower),
            registry
        );
    }

    /// <summary>
    /// Publishes the setting of projector brightness to the command bus.
    /// A projector that is off, or a brightness outside 0 to 100, is refused.
    /// </summary>
    /// <param name="projectorBrightness">Each projector with the brightness to give it, in percent.</param>
    /// <param name="registry"></param>
    public static void SetBrightness(
        List<(Projector, double)> projectorBrightness,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new SetProjectorBrightnessCommand(),
            new SetProjectorBrightnessCommandArgs(projectorBrightness),
            registry
        );
    }
}
