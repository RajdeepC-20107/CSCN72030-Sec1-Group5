namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Sets the volume of the given stereo speakers. A volume above a speaker's
/// maximum is held at that maximum.
/// </summary>
/// <param name="RequestId"></param>
/// <param name="Payload"></param>
public sealed record SetSpeakerVolumeRequest(
    string? RequestId,
    SetSpeakerVolumePayload Payload
) : ApiRequest(RequestId);

/// <param name="Speakers">Guids of the stereo speakers to change.</param>
/// <param name="Volume">The volume asked for, from 0 to 100 percent.</param>
public sealed record SetSpeakerVolumePayload(
    HashSet<Guid> Speakers,
    double Volume
);
