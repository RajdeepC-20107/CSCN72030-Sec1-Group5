namespace SCADAHMI_API.Contracts.Requests;

/// <summary>
/// Base envelope for requests sent by a client. It covers commands published
/// to the command bus as well as device creation and removal.
/// </summary>
/// <param name="RequestId">Correlation id echoed back in the response.</param>
public abstract record ApiRequest(
    string? RequestId
);
