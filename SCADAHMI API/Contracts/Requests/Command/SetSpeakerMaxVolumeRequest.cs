namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Sets the maximum volume of the given stereo speakers.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetSpeakerMaxVolumeRequest(
    string? RequestId,
    SetSpeakerMaxVolumePayload Payload
) : ApiRequest(RequestId);

/// <param name="Speakers">Guids of the stereo speakers to change.</param>
/// <param name="MaxVolume">The new maximum volume, from 0 to 100 percent.</param>
public sealed record SetSpeakerMaxVolumePayload(
    HashSet<Guid> Speakers,
    double MaxVolume
);
