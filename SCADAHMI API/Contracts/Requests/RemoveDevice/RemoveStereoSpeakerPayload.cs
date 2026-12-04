namespace SCADAHMI_API.Contracts.Requests.RemoveDevice;

/// <summary>
/// Remove device payload for StereoSpeakers.
/// </summary>
/// <param name="Guid"></param>
public sealed record RemoveStereoSpeakerPayload(
    Guid Guid
) : RemoveDevicePayload(Guid);
