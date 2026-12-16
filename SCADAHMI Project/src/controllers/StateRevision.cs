namespace SCADAHMI_Project;

/// <summary>
/// Monotonic revision counter for SCADA state changes.
/// Registries can share one revision so device and motion-senseable changes
/// advance the same snapshot/log version.
/// </summary>
public sealed class StateRevision
{
    private int current;

    /// <summary>
    /// The process-wide shared revision used by the singleton registries.
    /// </summary>
    public static StateRevision Shared { get; } = new();

    /// <summary>
    /// The current revision.
    /// </summary>
    public int Current => Volatile.Read(ref current);

    /// <summary>
    /// Advances the revision and returns the new value.
    /// </summary>
    public int Next() => Interlocked.Increment(ref current);
}
