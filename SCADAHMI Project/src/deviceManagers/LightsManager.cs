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
    /// How long the lights stay bright after an entrance door opens.
    /// </summary>
    public static readonly TimeSpan DOOR_BRIGHTEN_DURATION = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The show rules use the same gate as commands and polling, so they
    /// cannot run over each other and no two locks are taken in opposite order.
    /// </summary>
    private static Lock showGate => DeviceGate.Gate;

    private sealed class DoorBrightenState
    {
        public CancellationTokenSource? Cts;
        public bool RestorePendingAfterShow;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DeviceRegistry, DoorBrightenState> doorBrightenStates = new();
    private static readonly Lock doorBrightenStatesGate = new();

    private static DoorBrightenState GetDoorBrightenState(DeviceRegistry registry)
    {
        lock (doorBrightenStatesGate)
        {
            return doorBrightenStates.GetOrCreateValue(registry);
        }
    }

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
    /// Raises the lights temporarily when an entrance door opens during a show.
    /// If the lights are already brightened for a door, the timer resets. If the
    /// show ends while they are brightened, they stay brightened until the timer
    /// ends and then return to their pre-show level.
    /// </summary>
    public static bool BrightenForDoor(
        ShowState? show = null,
        DeviceRegistry? registry = null,
        TimeSpan? duration = null)
    {
        show ??= ShowState.Instance;
        registry ??= DeviceRegistry.Instance;
        TimeSpan wait = duration ?? DOOR_BRIGHTEN_DURATION;

        lock (showGate)
        {
            if (!show.Playing)
            {
                return false;
            }

            DoorBrightenState state = GetDoorBrightenState(registry);
            IReadOnlyList<Lights> lights = registry.GetDevicesOfType<Lights>();
            bool hasShowManagedLights = lights.Any(light => light.LevelBeforeShow is not null);
            if (!hasShowManagedLights && state.Cts is null)
            {
                return false;
            }

            // Raise immediately using the normal command path (bumps version/pushes snapshot).
            RaiseForMotion(registry);
            ScheduleDoorBrightenRestore(show, registry, wait, state);
            return true;
        }
    }

    /// <summary>
    /// Brings the lights back after a show. Each light that was there when
    /// the show started goes back to the level it had before it, unless it
    /// was changed by hand since the show rules last moved it, in which case
    /// it stays where it is. If a door-open brighten is active, the lights stay
    /// brightened and are restored when that timer ends.
    /// </summary>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    public static void RestoreAfterShow(DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;

        lock (showGate)
        {
            DoorBrightenState state = GetDoorBrightenState(registry);
            if (state.Cts is not null)
            {
                state.RestorePendingAfterShow = true;
                return;
            }

            RestoreAfterShowNow(registry, state);
        }
    }

    private static void ScheduleDoorBrightenRestore(ShowState show, DeviceRegistry registry, TimeSpan duration, DoorBrightenState state)
    {
        state.Cts?.Cancel();
        state.Cts?.Dispose();

        CancellationTokenSource cts = new();
        state.Cts = cts;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(duration, cts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            bool shouldPublish = false;
            lock (showGate)
            {
                if (!ReferenceEquals(state.Cts, cts))
                {
                    return;
                }

                state.Cts.Dispose();
                state.Cts = null;

                if (show.Playing)
                {
                    shouldPublish = DimToShowLevel(registry);
                }
                else if (state.RestorePendingAfterShow)
                {
                    state.RestorePendingAfterShow = false;
                    shouldPublish = RestoreAfterShowNow(registry, state);
                }
            }

            // Ensure clients get a post-timer snapshot even if command execution path
            // did not advance version for an unexpected reason.
            if (shouldPublish)
            {
                // CommandBus already marks changed on actual command changes; this is a no-op safety net
                // only when no version bump happened would be ideal, but bumping here guarantees delivery.
                // Keep it idempotent by publishing via registry change.
                registry.MarkChanged();
            }
        });
    }

    private static bool DimToShowLevel(DeviceRegistry registry)
    {
        IReadOnlyList<Lights> lights = registry.GetDevicesOfType<Lights>();
        List<(Lights, double)> changes = [];

        foreach (Lights light in lights)
        {
            if (light.LevelBeforeShow is null
                || light.AutomaticLevel is not double automatic
                || light.TargetBrightness != automatic)
            {
                continue;
            }

            double target = Math.Min(light.TargetBrightness, DIM_LEVEL);
            if (Math.Abs(target - light.TargetBrightness) < 0.0001) continue;
            changes.Add((light, target));
        }

        if (changes.Count == 0)
        {
            return false;
        }

        Dictionary<Guid, double> previous = lights.ToDictionary(l => l.Guid, l => l.TargetBrightness);
        int beforeVersion = registry.Version;
        SetBrightness(changes, registry);

        bool changed = registry.Version != beforeVersion;
        foreach (Lights light in lights)
        {
            if (light.LevelBeforeShow is null || light.AutomaticLevel is null)
            {
                continue;
            }

            if (previous[light.Guid] != light.TargetBrightness)
            {
                light.AutomaticLevel = light.TargetBrightness;
            }
        }

        return changed;
    }

    private static void RestoreAfterShowNow(DeviceRegistry registry)
    {
        RestoreAfterShowNow(registry, GetDoorBrightenState(registry));
    }

    private static bool RestoreAfterShowNow(DeviceRegistry registry, DoorBrightenState state)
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

        state.RestorePendingAfterShow = false;

        if (restores.Count > 0)
        {
            int beforeVersion = registry.Version;
            SetBrightness(restores, registry);
            return registry.Version != beforeVersion;
        }

        return false;
    }

    public static void ResetDoorBrightenStateForTests()
    {
        lock (showGate)
        {
            lock (doorBrightenStatesGate)
            {
                // ConditionalWeakTable has no clear/enumerate; tests use isolated registries.
            }
        }
    }

    public static void ResetDoorBrightenStateForTests(DeviceRegistry registry)
    {
        lock (showGate)
        {
            DoorBrightenState state = GetDoorBrightenState(registry);
            state.Cts?.Cancel();
            state.Cts?.Dispose();
            state.Cts = null;
            state.RestorePendingAfterShow = false;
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
