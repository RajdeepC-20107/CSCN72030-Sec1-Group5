using System;

namespace SCADAHMI_Project;

/// <summary>
/// Makes managing different Lights commands/actions
/// easy by providing methods for them.
/// </summary>
public class LightsManager : IDeviceManager<Lights, CreateLightsArgs>
{
    /// <summary>
    /// The level the lights are dimmed to when the show starts, in percent.
    /// </summary>
    public const double DIM_LEVEL = 15;

    /// <summary>
    /// The level the lights rise to when something moves while the show
    /// plays, in percent.
    /// </summary>
    public const double MOTION_LEVEL = 60;

    /// <summary>
    /// The show rules use the same gate as commands and polling, so they
    /// cannot run over each other and no two locks are taken in opposite order.
    /// </summary>
    private static Lock showGate => DeviceGate.Gate;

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

    /// <summary>
    /// Makes the lights follow a show: they dim when it starts, and when it
    /// ends they go back as <see cref="RestoreAfterShow"/> describes.
    /// </summary>
    /// <param name="show">The show to follow.</param>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    public static void FollowShow(ShowState show, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        show.Started += (_, _) => DimForShow(registry);
        show.Ended += (_, _) => RestoreAfterShow(registry);
    }

    /// <summary>
    /// Dims the lights to <see cref="DIM_LEVEL"/> for a show. A light that is
    /// already dimmer is left as it is. Each light remembers the level it had
    /// so <see cref="RestoreAfterShow"/> can bring it back.
    /// </summary>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    public static void DimForShow(DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;

        lock (showGate)
        {
            IReadOnlyList<Lights> lights = registry.GetDevicesOfType<Lights>();
            foreach (Lights light in lights)
            {
                light.LevelBeforeShow = light.TargetBrightness;
                light.AutomaticLevel = light.TargetBrightness;
            }

            ApplyShowRule(lights, level => Math.Min(level, DIM_LEVEL), recordEveryLight: true, registry);
        }
    }

    /// <summary>
    /// Raises the lights to <see cref="MOTION_LEVEL"/> because something
    /// moved while the show plays. A light that is already brighter is left
    /// as it is. The caller decides whether a show is playing.
    /// </summary>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    public static void RaiseForMotion(DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;

        lock (showGate)
        {
            IReadOnlyList<Lights> lights = registry.GetDevicesOfType<Lights>();
            ApplyShowRule(lights, level => Math.Max(level, MOTION_LEVEL), recordEveryLight: false, registry);
        }
    }

    /// <summary>
    /// Brings the lights back after a show. Each light that was there when
    /// the show started goes back to the level it had before it, unless it
    /// was changed by hand since the show rules last moved it, in which case
    /// it stays where it is.
    /// </summary>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    public static void RestoreAfterShow(DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;

        lock (showGate)
        {
            List<(Lights, double)> restores = [];

            foreach (Lights light in registry.GetDevicesOfType<Lights>())
            {
                if (light.LevelBeforeShow is double before
                    && light.AutomaticLevel is double automatic
                    && light.TargetBrightness == automatic)
                {
                    restores.Add((light, before));
                }

                light.LevelBeforeShow = null;
                light.AutomaticLevel = null;
            }

            if (restores.Count > 0)
            {
                SetBrightness(restores, registry);
            }
        }
    }

    /// <summary>
    /// Sets every light to the level the rule gives it, then remembers the
    /// level for the lights that take part in the show so a later change by
    /// hand can be told apart.
    /// </summary>
    /// <param name="lights">The lights to change.</param>
    /// <param name="next">Gives the new level for a light's current level.</param>
    /// <param name="recordEveryLight">True to remember the level of every light, false to remember it only for lights the rule moved.</param>
    /// <param name="registry">The registry the lights are in.</param>
    private static void ApplyShowRule(
        IReadOnlyList<Lights> lights,
        Func<double, double> next,
        bool recordEveryLight,
        DeviceRegistry registry)
    {
        Dictionary<Guid, double> previous = lights.ToDictionary(l => l.Guid, l => l.TargetBrightness);

        List<(Lights, double)> changes = lights
            .Select(light => (light, next(light.TargetBrightness)))
            .ToList();

        if (changes.Count > 0)
        {
            SetBrightness(changes, registry);
        }

        foreach (Lights light in lights)
        {
            if (light.AutomaticLevel is null)
            {
                continue;
            }

            if (recordEveryLight || previous[light.Guid] != light.TargetBrightness)
            {
                light.AutomaticLevel = light.TargetBrightness;
            }
        }
    }
}
