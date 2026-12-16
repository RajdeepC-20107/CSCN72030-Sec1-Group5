namespace SCADAHMI_Project;

/// <summary>
/// Makes managing Seat objects easy by providing methods for them.
/// Seats are motion-senseable objects, not devices, so they are stored in a
/// <see cref="MotionSenseableRegistry"/> instead of the device registry.
/// </summary>
public static class SeatManager
{
    /// <summary>
    /// Creates a seat and subscribes it to the motion-senseable registry.
    /// </summary>
    /// <param name="args">The values used to create the seat.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>The created seat if added to the registry. Otherwise, null.</returns>
    public static Seat? CreateSeat(CreateSeatArgs args, MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;

        Seat seat = new(args.Position);
        return registry.Subscribe(seat) ? seat : null;
    }

    /// <summary>
    /// Gets a seat by GUID.
    /// </summary>
    /// <param name="guid">The GUID of the seat.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>The seat if found, otherwise null.</returns>
    public static Seat? GetSeat(Guid guid, MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;
        return registry.Get(guid) as Seat;
    }

    /// <summary>
    /// Removes a seat from the motion-senseable registry.
    /// </summary>
    /// <param name="seat">The seat to remove.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>True if the removal succeeds, false if not.</returns>
    public static bool RemoveSeat(Seat seat, MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;
        return registry.Unsubscribe(seat);
    }

    /// <summary>
    /// Removes a seat by GUID.
    /// </summary>
    /// <param name="guid">The GUID of the seat to remove.</param>
    /// <param name="registry">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>True if the removal succeeds, false if not.</returns>
    public static bool RemoveSeat(Guid guid, MotionSenseableRegistry? registry = null)
    {
        registry ??= MotionSenseableRegistry.Instance;
        Seat? seat = GetSeat(guid, registry);
        return seat is not null && registry.Unsubscribe(seat);
    }
}
