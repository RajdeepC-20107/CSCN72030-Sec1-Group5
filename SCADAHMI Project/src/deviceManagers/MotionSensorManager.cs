namespace SCADAHMI_Project;

/// <summary>
/// Makes managing MotionSensor devices easy by providing methods for them.
/// Device managers only subscribe/unsubscribe devices and publish commands.
/// A sensor's seats are subscribed to a <see cref="MotionSenseableRegistry"/>
/// together with the sensor.
/// </summary>
public class MotionSensorManager : IDeviceManager<MotionSensor, CreateMotionSensorArgs>
{
    private MotionSensorManager() {}

    public static MotionSensor? CreateDevice(CreateMotionSensorArgs args, DeviceRegistry? registry = null)
    {
        return CreateDevice(args, registry, null);
    }

    /// <summary>
    /// Creates and subscribes a sensor, and subscribes its seats.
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
        registry ??= DeviceRegistry.Instance;
        senseables ??= MotionSenseableRegistry.Instance;

        MotionSensor device = new(args.DataFilePath, args.SeatCount);
        if (!registry.Subscribe(device))
        {
            return null;
        }

        foreach (Seat seat in device.Seats)
        {
            senseables.Subscribe(seat);
        }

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
    /// Unsubscribes a sensor and its seats.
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
}
