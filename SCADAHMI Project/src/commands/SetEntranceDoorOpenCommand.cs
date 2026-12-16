namespace SCADAHMI_Project;

/// <summary>
/// Command to set whether the specified entrance doors are open.
/// </summary>
public sealed class SetEntranceDoorOpenCommand
    : IMotionSenseableCommand<SetEntranceDoorOpenCommandArgs>
{
    bool IMotionSenseableCommand<SetEntranceDoorOpenCommandArgs>.Execute(
        MotionSenseableRegistry registry,
        SetEntranceDoorOpenCommandArgs args
    )
    {
        bool changed = false;

        foreach (var (door, opened) in args.DoorStates)
        {
            if (registry.Get(door.Guid) is EntranceDoor subscribed && subscribed.Opened != opened)
            {
                subscribed.Opened = opened;
                changed = true;
            }
        }

        return changed;
    }
}
