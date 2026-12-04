namespace SCADAHMI_Project;

/// <summary>
/// Command that sets the brightness of projectors that are on (FR-003).
/// A brightness outside 0 to 100, or a projector that is off, is refused
/// and nothing changes.
/// </summary>
public sealed class SetProjectorBrightnessCommand
    : IDeviceCommand<SetProjectorBrightnessCommandArgs>
{
    bool IDeviceCommand<SetProjectorBrightnessCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        SetProjectorBrightnessCommandArgs args
    ) {
        var projectors = deviceRegistry.GetDevicesOfType<Projector>()
            .ToDictionary(d => d.Guid);

        bool changed = false;

        foreach(var (projector, brightness) in args.ProjectorBrightness)
        {
            if(!projectors.TryGetValue(projector.Guid, out Projector? subscribed)
                || !subscribed.PowerOn
                || !double.IsFinite(brightness)
                || brightness < Projector.MIN_BRIGHTNESS
                || brightness > Projector.MAX_BRIGHTNESS)
            {
                continue;
            }

            if(subscribed.TargetBrightness != brightness)
            {
                subscribed.TargetBrightness = brightness;
                changed = true;
            }
        }

        return changed;
    }
}
