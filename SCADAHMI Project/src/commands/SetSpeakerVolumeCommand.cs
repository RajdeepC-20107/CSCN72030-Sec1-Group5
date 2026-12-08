namespace SCADAHMI_Project;

/// <summary>
/// Command that sets the volume of stereo speakers. The volume is held
/// between 0 and the speaker's maximum volume, so no command can make a
/// speaker louder than the operator allows (FR-006).
/// </summary>
public sealed class SetSpeakerVolumeCommand
    : IDeviceCommand<SetSpeakerVolumeCommandArgs>
{
    bool IDeviceCommand<SetSpeakerVolumeCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        SetSpeakerVolumeCommandArgs args
    ) {
        var speakers = deviceRegistry.GetDevicesOfType<StereoSpeaker>()
            .ToDictionary(d => d.Guid);

        bool changed = false;

        foreach(var (speaker, volume) in args.SpeakerVolumes)
        {
            if(!speakers.TryGetValue(speaker.Guid, out StereoSpeaker? subscribed))
            {
                continue;
            }

            double held = Math.Clamp(volume, 0, subscribed.MaxVolume);

            if(subscribed.Volume != held)
            {
                subscribed.Volume = held;
                changed = true;
            }
        }

        return changed;
    }
}
