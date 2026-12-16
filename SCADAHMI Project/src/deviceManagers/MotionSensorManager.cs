using System.Runtime.CompilerServices;

namespace SCADAHMI_Project;

/// <summary>
/// Makes managing MotionSensor devices easy by providing methods for them.
/// Device managers only subscribe/unsubscribe devices and publish commands.
/// A sensor observes motion-senseable objects assigned to it and reports sensed
/// changes to <see cref="HandleSensed"/>.
/// </summary>
public class MotionSensorManager : IDeviceManager<MotionSensor, CreateMotionSensorArgs>
{
    /// <summary>
    /// For each object, the change that was last handled, so two sensors that
    /// see the same change only act once.
    /// </summary>
    private static readonly ConditionalWeakTable<IMotionSenseable, StrongBox<long>> handled = new();

    private static readonly Lock handledGate = new();

    private MotionSensorManager() {}

    public static MotionSensor? CreateDevice(CreateMotionSensorArgs args, DeviceRegistry? registry = null)
    {
        return CreateDevice(args, registry, null, null);
    }

    /// <summary>
    /// Creates and subscribes a sensor. It observes no objects until assigned.
    /// </summary>
    public static MotionSensor? CreateDevice(
        CreateMotionSensorArgs args,
        DeviceRegistry? registry,
        MotionSenseableRegistry? senseables)
    {
        return CreateDevice(args, registry, senseables, null);
    }

    /// <summary>
    /// Creates and subscribes a sensor. Whatever the sensor sees changing is
    /// handled by <see cref="HandleSensed"/>.
    /// </summary>
    public static MotionSensor? CreateDevice(
        CreateMotionSensorArgs args,
        DeviceRegistry? registry,
        MotionSenseableRegistry? senseables,
        ShowState? show)
    {
        registry ??= DeviceRegistry.Instance;
        senseables ??= MotionSenseableRegistry.Instance;
        show ??= ShowState.Instance;

        MotionSensor device = new(args.DataFilePath);
        if (!registry.Subscribe(device))
        {
            return null;
        }

        device.Sensed += (_, senseable) => HandleSensed(senseable, show, registry, senseables);
        return device;
    }

    public static MotionSensor? GetDevice(Guid guid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.GetDeviceOfType<MotionSensor>(guid);
    }

    public static bool RemoveDevice(MotionSensor device, DeviceRegistry? registry = null)
    {
        return RemoveDevice(device, registry, null);
    }

    /// <summary>
    /// Unsubscribes a sensor and stops it observing objects.
    /// </summary>
    public static bool RemoveDevice(
        MotionSensor device,
        DeviceRegistry? registry,
        MotionSenseableRegistry? senseables)
    {
        registry ??= DeviceRegistry.Instance;
        _ = senseables;

        if (!registry.Unsubscribe(device))
        {
            return false;
        }

        foreach (IMotionSenseable observed in device.Observed)
        {
            device.StopObserving(observed);
        }

        return true;
    }

    public static bool RemoveDevice(Guid deviceGuid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        MotionSensor? device = GetDevice(deviceGuid, registry);
        if(device is null)
        {
            return false;
        }

        return RemoveDevice(device, registry, null);
    }

    public static bool ObserveSenseable(
        MotionSensor sensor,
        Guid senseableGuid,
        DeviceRegistry? registry = null,
        MotionSenseableRegistry? senseables = null)
    {
        registry ??= DeviceRegistry.Instance;
        senseables ??= MotionSenseableRegistry.Instance;
        if (registry.GetDeviceOfType<MotionSensor>(sensor.Guid) is null) return false;
        IMotionSenseable? senseable = senseables.Get(senseableGuid);
        return senseable is not null && sensor.Observe(senseable);
    }

    public static bool StopObservingSenseable(
        MotionSensor sensor,
        Guid senseableGuid,
        DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        if (registry.GetDeviceOfType<MotionSensor>(sensor.Guid) is null) return false;
        IMotionSenseable? observed = sensor.Observed.FirstOrDefault(s => s.Guid == senseableGuid);
        return observed is not null && sensor.StopObserving(observed);
    }

    /// <summary>
    /// Runs what should happen when an observed object changed. A seat
    /// occupancy change rebalances speakers for the occupied seats. Any sensed
    /// motion during a playing show raises the lights; an entrance door opening
    /// uses a temporary timed brighten. Two sensors that observe the same object
    /// and see the same change only handle it once.
    /// </summary>
    /// <param name="senseable">The object that changed.</param>
    /// <param name="show">Defaults to ShowState.Instance.</param>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    /// <param name="senseables">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>True when an action was taken.</returns>
    public static bool HandleSensed(
        IMotionSenseable senseable,
        ShowState? show = null,
        DeviceRegistry? registry = null,
        MotionSenseableRegistry? senseables = null)
    {
        show ??= ShowState.Instance;
        registry ??= DeviceRegistry.Instance;
        senseables ??= MotionSenseableRegistry.Instance;

        lock (handledGate)
        {
            StrongBox<long> last = handled.GetOrCreateValue(senseable);
            long current = senseable.ChangeCount;
            if (last.Value == current)
            {
                return false;
            }

            last.Value = current;
        }

        switch (senseable)
        {
            case Seat:
            {
                bool rebalanced = StereoSpeakerManager.RebalanceToTakenSeats(registry, senseables);
                bool raised = false;
                if (show.Playing)
                {
                    LightsManager.RaiseForMotion(registry);
                    raised = true;
                }

                return rebalanced || raised;
            }

            case EntranceDoor door when door.Opened:
                return LightsManager.BrightenForDoor(show, registry);

            default:
                return false;
        }
    }
}
