namespace SCADAHMI_Project;

/// <summary>Persists and applies one physical output channel's EQ profile.</summary>
public sealed class SetEqualizerCommand : IDeviceCommand<SetEqualizerCommandArgs>
{
    public bool Execute(DeviceRegistry deviceRegistry, SetEqualizerCommandArgs args)
    {
        AudioOutputChannel? output = deviceRegistry.GetDevicesOfType<AudioOutputChannel>()
            .FirstOrDefault(x => x.Uid == args.DeviceUid);
        if (output is null) throw new InvalidOperationException("The selected audio output channel is no longer available.");
        args.ApplyProfile(args.DeviceUid, args.Profile);
        output.SetEqualizer(args.Profile);
        return true;
    }
}
