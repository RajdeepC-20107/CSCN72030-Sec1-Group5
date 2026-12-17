using System.Collections.Concurrent;
using System.Linq;

namespace SCADAHMI_Project;

/// <summary>
/// Class for containing all devices that are to be subscribed and
/// unsubscribed as well as modified.
/// </summary>
public class DeviceRegistry
{
    /// <summary>
    /// The global DeviceRegistry singleton.
    /// </summary>
    public static DeviceRegistry Instance { get; } = new();

    private readonly ConcurrentDictionary<Guid, Device> devices = new();
    private SharedRegistry? scope;

    public DeviceRegistry() { }

    internal void Bind(SharedRegistry scope)
    {
        if (this.scope is not null && !ReferenceEquals(this.scope, scope))
        {
            throw new InvalidOperationException("DeviceRegistry is already part of a different SharedRegistry.");
        }

        this.scope = scope;
    }

    private SharedRegistry Scope => scope ??= new SharedRegistry(this, new MotionSenseableRegistry());

    /// <summary>
    /// Raised whenever the registry revision advances. Any mutation that
    /// calls <see cref="MarkChanged"/> automatically notifies listeners,
    /// regardless of whether a command, a manager, or the device poll performed it.
    /// </summary>
    public event EventHandler<int>? Changed;

    /// <summary>
    /// Monotonic revision of the registry; clients use it to detect changes.
    /// </summary>
    public int Version => Scope.Version;

    /// <summary>
    /// Bumps the revision after a device or its state has changed.
    /// </summary>
    /// <returns>The new shared revision.</returns>
    public int MarkChanged()
    {
        int next = Scope.Next();
        Changed?.Invoke(this, next);
        return next;
    }
    
    /// <summary>
    /// Subscribe a device to be affected by commands.
    /// </summary>
    /// <typeparam name="TDevice"></typeparam>
    /// <param name="instance"></param>
    /// <returns>Whether the subscribe succeeds or not.</returns>
    public bool Subscribe<TDevice>(TDevice instance)
        where TDevice : Device
    {
        if (!devices.TryAdd(instance.Guid, instance))
        {
            return false;
        }

        MarkChanged();
        return true;
    }

    /// <summary>
    /// Unsubscribe a device to no longer be affected by commands.
    /// </summary>
    /// <typeparam name="TDevice"></typeparam>
    /// <param name="instance"></param>
    /// <returns>Whether the unsubscribe succeeds or not.</returns>
    public bool Unsubscribe<TDevice>(TDevice instance)
        where TDevice : Device
    {
        if (!devices.TryRemove(instance.Guid, out _))
        {
            return false;
        }

        MarkChanged();
        return true;
    }

    /// <summary>
    /// Get a subscribed device based on its GUID.
    /// </summary>
    /// <param name="guid"></param>
    /// <returns>The device if found, null if not.</returns>
    public Device? GetDevice(Guid guid)
    {
        devices.TryGetValue(guid, out Device? device);
        return device;
    }

    /// <summary>
    /// Get a subscribed device based on its GUID if the device type matches.
    /// </summary>
    /// <typeparam name="TDevice"></typeparam>
    /// <param name="guid"></param>
    /// <returns>The device if found and the type matches, null if not.</returns>
    public TDevice? GetDeviceOfType<TDevice>(Guid guid)
        where TDevice : Device
    {
        devices.TryGetValue(guid, out Device? device);
        if(device is null)
        {
            return null;
        }

        return device is TDevice typed 
            ? typed 
            : null;
    }

    /// <summary>
    /// Gets all subscribed devices.
    /// </summary>
    /// <returns>A read-only list of all devices.</returns>
    public IReadOnlyList<Device> GetDevices()
    {
        return devices.Values
            .OrderBy(d => d.Guid)
            .ToList();
    }

    /// <summary>
    /// Get all subscribed devices of a certain type.
    /// </summary>
    /// <typeparam name="TDevice"></typeparam>
    /// <returns>A read-only list of that certain device type.</returns>
    public IReadOnlyList<TDevice> GetDevicesOfType<TDevice>()
        where TDevice : Device
    {
        return devices.Values
            .OfType<TDevice>()
            .ToList();
    }
}
