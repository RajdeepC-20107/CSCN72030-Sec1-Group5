using System;

namespace SCADAHMI_Project;

/// <summary>
/// Makes managing different Lights commands/actions
/// easy by providing methods for them.
/// </summary>
public class LightsManager : IDeviceManager<Lights, CreateLightsArgs>
{
    private LightsManager() {}

    public static Lights? CreateDevice(CreateLightsArgs args, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        Lights device = new(args.DataFilePath);
        device.Red = args.Red ?? device.Red;
        device.Green = args.Green ?? device.Green;
        device.Blue = args.Blue ?? device.Blue;
        device.MinimumBrightness = args.MinimumBrightness ?? device.MinimumBrightness;
        device.MaximumBrightness = args.MaximumBrightness ?? device.MaximumBrightness;
        bool success = registry.Subscribe(device);
        return (success) ? device : null;
    }

    public static Lights? GetDevice(Guid guid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.GetDeviceOfType<Lights>(guid);
    }

    public static bool RemoveDevice(Lights device, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.Unsubscribe(device);
    }

    public static bool RemoveDevice(Guid deviceGuid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        Lights? device = GetDevice(deviceGuid, registry);
        if(device is null)
        {
            return false;
        }

        return registry.Unsubscribe(device);
    }

    /// <summary>
    /// Sets the RGB value of each light.
    /// Any null RGB fields are not affected.
    /// </summary>
    /// <param name="lights"></param>
    /// <param name="red"></param>
    /// <param name="green"></param>
    /// <param name="blue"></param>
    /// <param name="registry"></param>
    public static void SetLightsRGB(
        List<Lights> lights, 
        byte? red, 
        byte? green, 
        byte? blue,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new SetLightsRGBCommand(),
            new SetLightsRGBCommandArgs(lights, red, green, blue),
            registry
        );
    }

    /// <summary>
    /// Sets the level of each light, in percent. A level outside 0 to 100
    /// is refused. A level outside the light's own minimum and maximum is
    /// held at the nearest of them.
    /// </summary>
    /// <param name="lightBrightness">Each light with the level to give it.</param>
    /// <param name="registry"></param>
    public static void SetBrightness(
        List<(Lights, double)> lightBrightness,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new SetLightsBrightnessCommand(),
            new SetLightsBrightnessCommandArgs(lightBrightness),
            registry
        );
    }
}
