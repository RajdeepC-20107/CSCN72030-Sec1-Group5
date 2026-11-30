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
        StereoSpeaker device = new(args.Position, args.DataFilePath);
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
}
