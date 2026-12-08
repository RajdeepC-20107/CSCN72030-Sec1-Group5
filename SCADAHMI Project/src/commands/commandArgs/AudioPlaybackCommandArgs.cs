using System.Text.Json.Serialization;

namespace SCADAHMI_Project;

/// <summary>
/// Arguments for <see cref="AudioPlaybackCommand"/>.
/// </summary>
/// <param name="Devices">The playback devices to control.</param>
/// <param name="Action">What to do.</param>
/// <param name="PositionSeconds">Target position; only used by <see cref="AudioPlaybackAction.Seek"/>.</param>
/// <param name="Outcome">
/// Optional. Receives each device's real result. Not part of the logged arguments.
/// </param>
public sealed record AudioPlaybackCommandArgs
(
    List<Guid> Devices,
    AudioPlaybackAction Action,
    double? PositionSeconds = null,
    [property: JsonIgnore] PlaybackOutcome? Outcome = null
): CommandArgs;
