namespace SCADAHMI_API.Contracts.Requests.RemoveDevice;

/// <summary>
/// Remove device payload for Projectors.
/// </summary>
/// <param name="Guid"></param>
public sealed record RemoveProjectorPayload(
    Guid Guid
) : RemoveDevicePayload(Guid);
