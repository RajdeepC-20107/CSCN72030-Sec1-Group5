using System.Collections.Concurrent;

namespace SCADAHMI_Project;

/// <summary>
/// Holds the things that are not devices but that motion sensors observe,
/// such as seats and the entrance door. It works like the
/// <see cref="DeviceRegistry"/>, for objects that have no commands of their own.
/// </summary>
public class MotionSenseableRegistry
{
    /// <summary>
    /// The global MotionSenseableRegistry singleton.
    /// </summary>
    public static MotionSenseableRegistry Instance { get; } = new();

    /// <summary>
    /// The container for all senseable objects.
    /// </summary>
    private readonly ConcurrentDictionary<Guid, IMotionSenseable> senseables = new();

    /// <summary>
    /// Adds an object so motion sensors can observe it.
    /// </summary>
    /// <param name="senseable">The object to add.</param>
    /// <returns>False when the object is already in the registry.</returns>
    public bool Subscribe(IMotionSenseable senseable)
    {
        return senseables.TryAdd(senseable.Guid, senseable);
    }

    /// <summary>
    /// Removes an object so motion sensors no longer see it.
    /// </summary>
    /// <param name="senseable">The object to remove.</param>
    /// <returns>False when the object was not in the registry.</returns>
    public bool Unsubscribe(IMotionSenseable senseable)
    {
        return senseables.TryRemove(senseable.Guid, out _);
    }

    /// <summary>
    /// Gets an object based on its GUID.
    /// </summary>
    /// <param name="guid">The GUID of the object.</param>
    /// <returns>The object if found, null if not.</returns>
    public IMotionSenseable? Get(Guid guid)
    {
        senseables.TryGetValue(guid, out IMotionSenseable? senseable);
        return senseable;
    }

    /// <summary>
    /// Gets every object in the registry.
    /// </summary>
    /// <returns>A read-only list of all objects, ordered by GUID.</returns>
    public IReadOnlyList<IMotionSenseable> GetAll()
    {
        return senseables.Values
            .OrderBy(s => s.Guid)
            .ToList();
    }

    /// <summary>
    /// Gets every object of a certain type.
    /// </summary>
    /// <typeparam name="TSenseable">The type of object to get.</typeparam>
    /// <returns>A read-only list of objects of that type.</returns>
    public IReadOnlyList<TSenseable> GetAllOfType<TSenseable>()
        where TSenseable : IMotionSenseable
    {
        return senseables.Values
            .OfType<TSenseable>()
            .ToList();
    }
}
