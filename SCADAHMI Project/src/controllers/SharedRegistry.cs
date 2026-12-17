namespace SCADAHMI_Project;

/// <summary>
/// A non-replaceable composition of a device registry and a motion-senseable
/// registry that share one snapshot/log version counter.
/// </summary>
public sealed class SharedRegistry
{
    private int current;

    /// <summary>
    /// The global default composition (wraps the default singleton registries).
    /// </summary>
    public static SharedRegistry Instance { get; } = new(DeviceRegistry.Instance, MotionSenseableRegistry.Instance);

    /// <summary>The device registry in this composition.</summary>
    public DeviceRegistry Devices { get; }

    /// <summary>The motion-senseable registry in this composition.</summary>
    public MotionSenseableRegistry MotionSenseables { get; }

    /// <summary>
    /// Creates a fresh isolated composition with its own registries and version.
    /// </summary>
    public SharedRegistry() : this(new DeviceRegistry(), new MotionSenseableRegistry())
    {
    }

    /// <summary>
    /// Creates a composition over the given registries with a shared version.
    /// </summary>
    public SharedRegistry(DeviceRegistry devices, MotionSenseableRegistry motionSenseables)
    {
        Devices = devices;
        MotionSenseables = motionSenseables;
        devices.Bind(this);
        motionSenseables.Bind(this);
    }

    /// <summary>The current shared version.</summary>
    public int Version => Volatile.Read(ref current);

    /// <summary>Advances and returns the shared version.</summary>
    public int Next() => Interlocked.Increment(ref current);
}
