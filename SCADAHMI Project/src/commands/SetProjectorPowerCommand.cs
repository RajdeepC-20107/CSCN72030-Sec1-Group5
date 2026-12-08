namespace SCADAHMI_Project;

/// <summary>
/// Command that turns projectors on or off (FR-003).
/// </summary>
public sealed class SetProjectorPowerCommand
    : IDeviceCommand<SetProjectorPowerCommandArgs>
{
    bool IDeviceCommand<SetProjectorPowerCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        SetProjectorPowerCommandArgs args
    ) {
        var projectors = deviceRegistry.GetDevicesOfType<Projector>()
            .ToDictionary(d => d.Guid);

        bool changed = false;

        foreach(var (projector, powerOn) in args.ProjectorPower)
        {
            if(projectors.TryGetValue(projector.Guid, out Projector? subscribed)
                && subscribed.PowerOn != powerOn)
            {
                subscribed.PowerOn = powerOn;
                changed = true;
            }
        }

        return changed;
    }
}
