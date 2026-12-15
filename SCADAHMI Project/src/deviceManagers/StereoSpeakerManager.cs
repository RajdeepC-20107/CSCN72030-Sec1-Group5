namespace SCADAHMI_Project;

/// <summary>
/// Makes managing StereoSpeaker devices easy by providing methods for them.
/// Device managers only subscribe/unsubscribe devices and publish commands.
/// </summary>
public class StereoSpeakerManager : IDeviceManager<StereoSpeaker, CreateStereoSpeakerArgs>
{
    private StereoSpeakerManager() {}

    public static StereoSpeaker? CreateDevice(CreateStereoSpeakerArgs args, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        StereoSpeaker device = new(args.Position, args.FocusPosition, args.DataFilePath);
        device.MaxVolume = args.MaxVolume ?? device.MaxVolume;
        bool success = registry.Subscribe(device);
        return (success) ? device : null;
    }

    public static StereoSpeaker? GetDevice(Guid guid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.GetDeviceOfType<StereoSpeaker>(guid);
    }

    public static bool RemoveDevice(StereoSpeaker device, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        return registry.Unsubscribe(device);
    }

    public static bool RemoveDevice(Guid deviceGuid, DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        StereoSpeaker? device = GetDevice(deviceGuid, registry);
        if(device is null)
        {
            return false;
        }

        return registry.Unsubscribe(device);
    }

    /// <summary>
    /// Publishes the setting of each speaker's maximum volume to the command bus.
    /// </summary>
    /// <param name="speakerMaxVolumes">Each speaker with its new maximum volume, in percent.</param>
    /// <param name="registry"></param>
    public static void SetMaxVolume(
        List<(StereoSpeaker, double)> speakerMaxVolumes,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new SetSpeakerMaxVolumeCommand(),
            new SetSpeakerMaxVolumeCommandArgs(speakerMaxVolumes),
            registry
        );
    }

    /// <summary>
    /// Publishes the setting of each speaker's volume to the command bus.
    /// The volume is held at or below the speaker's maximum.
    /// </summary>
    /// <param name="speakerVolumes">Each speaker with the volume asked for, in percent.</param>
    /// <param name="registry"></param>
    public static void SetVolume(
        List<(StereoSpeaker, double)> speakerVolumes,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new SetSpeakerVolumeCommand(),
            new SetSpeakerVolumeCommandArgs(speakerVolumes),
            registry
        );
    }
}
