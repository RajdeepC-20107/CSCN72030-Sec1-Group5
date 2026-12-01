using System;

namespace SCADAHMI_API.Data;

/// <summary>
/// A logged API request and the response it produced.
/// </summary>
public sealed class ApiEvent
{
    /// <summary>The database key. This is not the request's request id.</summary>
    public long Id { get; set; }

    /// <summary>
    /// The request envelope's identifier, or the one generated when the client
    /// did not send it. Repeats are allowed, so this is not a unique key.
    /// </summary>
    public string RequestId { get; set; } = "";

    /// <summary>When the response was produced, in UTC.</summary>
    public DateTimeOffset OccurredAt { get; set; }

    /// <summary>The concrete request type, such as <c>SetLightsRGBRequest</c>.</summary>
    public string RequestType { get; set; } = "";

    /// <summary>The request body as camelCase JSON.</summary>
    public string RequestJson { get; set; } = "";

    /// <summary>The response body as camelCase JSON.</summary>
    public string? ResponseJson { get; set; }

    /// <summary>The success flag from the response.</summary>
    public bool Success { get; set; }

    /// <summary>
    /// The HTTP status returned to the client. The response body does not carry
    /// it, so the controller records it here.
    /// </summary>
    public int StatusCode { get; set; }

    /// <summary>The error message from the response, or null when it succeeded.</summary>
    public string? Error { get; set; }

    /// <summary>
    /// The device registry version when the response was produced. For create
    /// and remove this is the only version record, because they do not run commands.
    /// </summary>
    public int Version { get; set; }
}
