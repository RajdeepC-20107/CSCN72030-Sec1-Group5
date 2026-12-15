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

    /// <summary>
    /// Publishes the rebalancing of speakers to the command bus. Each speaker's
    /// focus moves to the middle of the targets and the volumes follow each
    /// speaker's distance from it.
    /// </summary>
    /// <param name="speakers">The speakers to rebalance.</param>
    /// <param name="targets">The positions to focus the sound on.</param>
    /// <param name="registry"></param>
    public static void Rebalance(
        List<StereoSpeaker> speakers,
        List<Position3D> targets,
        DeviceRegistry? registry = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        CommandBus.Publish(
            new RebalanceSpeakersCommand(),
            new RebalanceSpeakersCommandArgs(speakers, targets),
            registry
        );
    }

    /// <summary>
    /// Rebalances every speaker for the seats that are taken.
    /// </summary>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    /// <param name="senseables">Defaults to MotionSenseableRegistry.Instance.</param>
    /// <returns>False when there are no speakers or no seat is taken, so nothing was published.</returns>
    public static bool RebalanceToTakenSeats(
        DeviceRegistry? registry = null,
        MotionSenseableRegistry? senseables = null
    )
    {
        registry ??= DeviceRegistry.Instance;
        senseables ??= MotionSenseableRegistry.Instance;

        List<Position3D> taken = senseables.GetAllOfType<Seat>()
            .Where(seat => seat.SeatedOn)
            .Select(seat => seat.Position)
            .ToList();
        List<StereoSpeaker> speakers = registry.GetDevicesOfType<StereoSpeaker>().ToList();

        if (taken.Count == 0 || speakers.Count == 0)
        {
            return false;
        }

        Rebalance(speakers, taken, registry);
        return true;
    }
}
