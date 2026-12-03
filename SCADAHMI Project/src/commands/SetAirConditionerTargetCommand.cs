namespace SCADAHMI_Project;

/// <summary>
/// Command that sets the target temperature of air conditioners (FR-003).
/// A target outside the allowed range is refused and nothing changes.
/// </summary>
public sealed class SetAirConditionerTargetCommand
    : IDeviceCommand<SetAirConditionerTargetCommandArgs>
{
    bool IDeviceCommand<SetAirConditionerTargetCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        SetAirConditionerTargetCommandArgs args
    ) {
        var conditioners = deviceRegistry.GetDevicesOfType<AirConditioner>()
            .ToDictionary(d => d.Guid);

        bool changed = false;

        foreach(var (conditioner, target) in args.Targets)
        {
            if(!conditioners.TryGetValue(conditioner.Guid, out AirConditioner? subscribed)
                || !double.IsFinite(target)
                || target < AirConditioner.MIN_TARGET_TEMPERATURE
                || target > AirConditioner.MAX_TARGET_TEMPERATURE)
            {
                continue;
            }

            if(subscribed.TargetTemperature != target)
            {
                subscribed.TargetTemperature = target;
                changed = true;
            }
        }

        return changed;
    }
}
