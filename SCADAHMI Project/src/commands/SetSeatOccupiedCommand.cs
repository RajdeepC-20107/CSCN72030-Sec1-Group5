namespace SCADAHMI_Project;

/// <summary>
/// Command to set whether the specified seats are occupied.
/// </summary>
public sealed class SetSeatOccupiedCommand
    : IMotionSenseableCommand<SetSeatOccupiedCommandArgs>
{
    bool IMotionSenseableCommand<SetSeatOccupiedCommandArgs>.Execute(
        MotionSenseableRegistry registry,
        SetSeatOccupiedCommandArgs args
    )
    {
        bool changed = false;

        foreach (var (seat, occupied) in args.SeatOccupancies)
        {
            if (registry.Get(seat.Guid) is Seat subscribed && subscribed.SeatedOn != occupied)
            {
                subscribed.SeatedOn = occupied;
                changed = true;
            }
        }

        return changed;
    }
}
