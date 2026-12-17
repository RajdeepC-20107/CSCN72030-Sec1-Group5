namespace SCADAHMI_API.Contracts.Requests.Show;

/// <summary>
/// Request envelope for starting the show.
/// </summary>
/// <param name="RequestId">Correlation id echoed back in the response.</param>
public sealed record StartShowRequest(
    string? RequestId
) : ApiRequest(RequestId);
