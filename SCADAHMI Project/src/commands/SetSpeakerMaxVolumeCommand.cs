namespace SCADAHMI_Project;

/// <summary>
/// Command that sets the maximum volume of stereo speakers (FR-006).
/// A speaker that is already louder than the new maximum is turned down
/// to it straight away.
/// </summary>
public sealed class SetSpeakerMaxVolumeCommand
    : IDeviceCommand<SetSpeakerMaxVolumeCommandArgs>
{
    bool IDeviceCommand<SetSpeakerMaxVolumeCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        SetSpeakerMaxVolumeCommandArgs args
    ) {
        var speakers = deviceRegistry.GetDevicesOfType<StereoSpeaker>()
            .ToDictionary(d => d.Guid);

        bool changed = false;

        foreach(var (speaker, maxVolume) in args.SpeakerMaxVolumes)
        {
            if(!speakers.TryGetValue(speaker.Guid, out StereoSpeaker? subscribed))
            {
                continue;
            }

            double before = subscribed.MaxVolume;
            double volumeBefore = subscribed.Volume;

            subscribed.MaxVolume = maxVolume;

            if(subscribed.Volume > subscribed.MaxVolume)
            {
                subscribed.Volume = subscribed.MaxVolume;
            }

            if(subscribed.MaxVolume != before || subscribed.Volume != volumeBefore)
            {
                changed = true;
            }
        }

        return changed;
    }
}
