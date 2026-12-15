using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.Requests.CreateDevice;

/// <summary>
/// Device creation payload for StereoSpeakers.
/// The data file comes from the layout; clients cannot choose a file path.
/// </summary>
/// <param name="Layout">"FrontLeft", "Center", "Surround" or "Rear" (defaults to FrontLeft). Gives the data file and the default positions.</param>
/// <param name="Position">Where the speaker is. Defaults to the layout's position.</param>
/// <param name="FocusPosition">The point its volume is focused on. Defaults to the layout's focus.</param>
/// <param name="MaxVolume"></param>
public sealed record CreateStereoSpeakerPayload(
    string? Layout,
    Position3D? Position,
    Position3D? FocusPosition,
    double? MaxVolume
) : CreateDevicePayload;
