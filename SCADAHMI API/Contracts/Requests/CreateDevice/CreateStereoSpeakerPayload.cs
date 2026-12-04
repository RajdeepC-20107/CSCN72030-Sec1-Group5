namespace SCADAHMI_API.Contracts.Requests.CreateDevice;

/// <summary>
/// Device creation payload for StereoSpeakers.
/// The data file comes from the position; clients cannot choose a file path.
/// </summary>
/// <param name="Position">"FrontLeft", "Center", "Surround" or "Rear" (defaults to FrontLeft).</param>
/// <param name="MaxVolume"></param>
public sealed record CreateStereoSpeakerPayload(
    string? Position,
    double? MaxVolume
) : CreateDevicePayload;
