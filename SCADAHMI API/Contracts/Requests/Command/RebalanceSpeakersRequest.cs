namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>
/// Rebalances every stereo speaker for the seats that are taken. The request
/// has no payload; the seats come from the motion sensors.
/// </summary>
/// <param name="RequestId"></param>
public sealed record RebalanceSpeakersRequest(
    string? RequestId
) : ApiRequest(RequestId);
