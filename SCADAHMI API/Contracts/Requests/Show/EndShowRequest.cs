namespace SCADAHMI_API.Contracts.Requests.Show;

/// <summary>
/// Request envelope for ending the show.
/// </summary>
/// <param name="RequestId">Correlation id echoed back in the response.</param>
public sealed record EndShowRequest(
    string? RequestId
) : ApiRequest(RequestId);
