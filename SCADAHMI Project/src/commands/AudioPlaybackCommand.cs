namespace SCADAHMI_Project;

public enum AudioPlaybackAction
{
    Play,
    Pause,
    TogglePlayPause,
    NextTrack,
    PreviousTrack,
    Seek
}

/// <summary>
/// Command that sends playback controls to audio playback devices.
/// Each device's real result is added to the arguments' outcome, if one was
/// given. Playback state lives in the player, not in the registry, so the
/// command never asks for a version change.
/// </summary>
public sealed class AudioPlaybackCommand
    : IDeviceCommand<AudioPlaybackCommandArgs>
{
    bool IDeviceCommand<AudioPlaybackCommandArgs>.Execute(
        DeviceRegistry deviceRegistry,
        AudioPlaybackCommandArgs args
    )
    {
        foreach (Guid deviceGuid in args.Devices)
        {
            AudioPlayback? device = deviceRegistry.GetDeviceOfType<AudioPlayback>(deviceGuid);

            if (device is null)
            {
                args.Outcome?.Add(deviceGuid, PlaybackResult.Failure(
                    PlaybackStatus.DeviceNotFound,
                    $"No playback device with GUID '{deviceGuid}' is registered."));
                continue;
            }

            PlaybackResult result = args.Action switch
            {
                AudioPlaybackAction.Play => device.Play(),
                AudioPlaybackAction.Pause => device.Pause(),
                AudioPlaybackAction.TogglePlayPause => device.TogglePlayPause(),
                AudioPlaybackAction.NextTrack => device.NextTrack(),
                AudioPlaybackAction.PreviousTrack => device.PreviousTrack(),
                AudioPlaybackAction.Seek => args.PositionSeconds is double position
                    ? device.Seek(position)
                    : PlaybackResult.Failure(
                        PlaybackStatus.InvalidArgument,
                        "Seek needs a position in seconds."),
                _ => PlaybackResult.Failure(
                    PlaybackStatus.InvalidArgument,
                    $"Unknown playback action '{args.Action}'.")
            };

            args.Outcome?.Add(deviceGuid, result);
        }

        return false;
    }
}
