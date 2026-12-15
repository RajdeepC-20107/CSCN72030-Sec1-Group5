using System.Runtime.CompilerServices;

namespace SCADAHMI_Project;

/// <summary>
/// Makes managing MotionSensor devices easy by providing methods for them.
/// Device managers only subscribe/unsubscribe devices and publish commands.
/// A sensor's seats are subscribed to a <see cref="MotionSenseableRegistry"/>
/// together with the sensor, and a sensor that sees something change tells
/// <see cref="HandleSensed"/>, which decides what to do about it.
/// </summary>
public class MotionSensorManager : IDeviceManager<MotionSensor, CreateMotionSensorArgs>
{
    /// <summary>
    /// For each object, the change that was last handled, so two sensors that
    /// see the same change only raise the lights once.
    /// </summary>
    private static readonly ConditionalWeakTable<IMotionSenseable, StrongBox<long>> handled = new();

    private static readonly Lock handledGate = new();

    private MotionSensorManager() {}

    public static MotionSensor? CreateDevice(CreateMotionSensorArgs args, DeviceRegistry? registry = null)
    {
        return CreateDevice(args, registry, null, null);
    }

    /// <summary>
    /// Creates and subscribes a sensor and its seats, using the default show.
    /// </summary>
    /// <param name="args"></param>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    /// <param name="senseables">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>The created sensor if added to the device registry. Otherwise, null.</returns>
    public static MotionSensor? CreateDevice(
        CreateMotionSensorArgs args,
        DeviceRegistry? registry,
        MotionSenseableRegistry? senseables)
    {
        return CreateDevice(args, registry, senseables, null);
    }

    /// <summary>
    /// Creates and subscribes a sensor and its seats. Whatever the sensor
    /// sees changing is handled by <see cref="HandleSensed"/>.
    /// </summary>
    /// <param name="args"></param>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    /// <param name="senseables">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <param name="show">The show the sensor reacts during. Defaults to ShowState.Instance.</param>
    /// <returns>The created sensor if added to the device registry. Otherwise, null.</returns>
    public static MotionSensor? CreateDevice(
        CreateMotionSensorArgs args,
        DeviceRegistry? registry,
        MotionSenseableRegistry? senseables,
        ShowState? show)
    {
        registry ??= DeviceRegistry.Instance;
        senseables ??= MotionSenseableRegistry.Instance;
        show ??= ShowState.Instance;

        MotionSensor device = new(args.DataFilePath, args.SeatCount);
        if (!registry.Subscribe(device))
        {
            return null;
        }

        foreach (Seat seat in device.Seats)
        {
            senseables.Subscribe(seat);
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
    /// Unsubscribes a sensor and its seats, and stops the sensor observing.
    /// </summary>
    /// <param name="device"></param>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    /// <param name="senseables">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>True if the removal succeeds, false if not.</returns>
    public static bool RemoveDevice(
        MotionSensor device,
        DeviceRegistry? registry,
        MotionSenseableRegistry? senseables)
    {
        registry ??= DeviceRegistry.Instance;
        senseables ??= MotionSenseableRegistry.Instance;

        if (!registry.Unsubscribe(device))
        {
            return false;
        }

        foreach (Seat seat in device.Seats)
        {
            senseables.Unsubscribe(seat);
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
