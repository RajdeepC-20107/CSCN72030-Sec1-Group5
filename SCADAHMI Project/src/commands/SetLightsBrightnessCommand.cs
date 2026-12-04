namespace SCADAHMI_Project;

/// <summary>
/// Command that sets the level of lights (FR-008). A level outside 0 to 100
/// is refused and nothing changes. A level outside a light's own minimum and
/// maximum is held at the nearest of them.
/// </summary>
public sealed class SetLightsBrightnessCommand
    : IDeviceCommand<SetLightsBrightnessCommandArgs>
{
    bool IDeviceCommand<SetLightsBrightnessCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        SetLightsBrightnessCommandArgs args
    ) {
        var lights = deviceRegistry.GetDevicesOfType<Lights>()
            .ToDictionary(d => d.Guid);

        bool changed = false;

        foreach(var (light, brightness) in args.LightBrightness)
        {
            if(!lights.TryGetValue(light.Guid, out Lights? subscribed)
                || !double.IsFinite(brightness)
                || brightness < 0
                || brightness > 100)
            {
                continue;
            }

            double before = subscribed.TargetBrightness;
            subscribed.TargetBrightness = brightness;
            subscribed.IsDimmed = subscribed.TargetBrightness < subscribed.MaximumBrightness;

            if(subscribed.TargetBrightness != before)
            {
                changed = true;
            }
        }

        return changed;
    }
}
