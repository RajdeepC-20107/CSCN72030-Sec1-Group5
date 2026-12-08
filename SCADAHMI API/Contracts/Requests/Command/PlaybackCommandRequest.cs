namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Controls playback on the hub computer.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record PlaybackCommandRequest(
    string? RequestId,
    PlaybackCommandPayload Payload
) : ApiRequest(RequestId);

/// <param name="Action">
/// One of Play, Pause, TogglePlayPause, NextTrack, PreviousTrack or Seek, by name
/// (case does not matter; numbers are rejected).
/// </param>
/// <param name="Devices">
/// Guids of the playback devices to control. Leave out (or send empty) to
/// control every playback device.
/// </param>
/// <param name="PositionSeconds">Where to move to, in seconds. Only used by Seek.</param>
public sealed record PlaybackCommandPayload(
    string? Action,
    HashSet<Guid>? Devices,
    double? PositionSeconds
);
