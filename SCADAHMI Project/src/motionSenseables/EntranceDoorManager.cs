namespace SCADAHMI_Project;

/// <summary>
/// Makes managing EntranceDoor objects easy by providing methods for them.
/// Entrance doors are motion-senseable objects, not devices, so they are stored
/// in a <see cref="MotionSenseableRegistry"/> instead of the device registry.
/// </summary>
public static class EntranceDoorManager
{
    /// <summary>
    /// Creates an entrance door and subscribes it to the motion-senseable registry.
    /// </summary>
    /// <param name="args">The values used to create the entrance door.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>The created entrance door if added to the registry. Otherwise, null.</returns>
    public static EntranceDoor? CreateEntranceDoor(
        CreateEntranceDoorArgs args,
        MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;

        EntranceDoor door = new()
        {
            Opened = args.Opened
        };
        return registry.Subscribe(door) ? door : null;
    }

    /// <summary>
    /// Gets an entrance door by GUID.
    /// </summary>
    /// <param name="guid">The GUID of the entrance door.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>The entrance door if found, otherwise null.</returns>
    public static EntranceDoor? GetEntranceDoor(Guid guid, MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;
        return registry.Get(guid) as EntranceDoor;
    }

    /// <summary>
    /// Removes an entrance door from the motion-senseable registry.
    /// </summary>
    /// <param name="door">The entrance door to remove.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>True if the removal succeeds, false if not.</returns>
    public static bool RemoveEntranceDoor(EntranceDoor door, MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;
        return registry.Unsubscribe(door);
    }

    /// <summary>
    /// Removes an entrance door by GUID.
    /// </summary>
    /// <param name="guid">The GUID of the entrance door to remove.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>True if the removal succeeds, false if not.</returns>
    public static bool RemoveEntranceDoor(Guid guid, MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;
        EntranceDoor? door = GetEntranceDoor(guid, registry);
        return door is not null && registry.Unsubscribe(door);
    }
}
