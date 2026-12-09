using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Requests.Show;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// Starts and ends the show. The automatic lights follow it: they dim when
/// it starts and rise when someone moves while it plays.
/// </summary>
/// <param name="lighting"></param>
/// <param name="registry"></param>
/// <param name="eventLog"></param>
[Route("api/[controller]")]
[ApiController]
public class ShowController(
    LightingAutomation lighting,
    DeviceRegistry registry,
    EventLogService eventLog
) : ControllerBase
{
    /// <summary>
    /// Whether the show is playing.
    /// </summary>
    [HttpGet]
    public IActionResult Get() =>
        Ok(new ShowStateDto(lighting.ShowPlaying));

    /// <summary>
    /// Starts the show and dims the lights.
    /// </summary>
    /// <param name="request">
    /// Optional envelope so a client can supply a request id. An empty body
    /// still starts the show, matching the endpoint's previous behaviour.
    /// </param>
    [HttpPost("start")]
    public IActionResult Start(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] StartShowRequest? request)
    {
        request ??= new StartShowRequest(null);
        string requestId = Normalize(request.RequestId);

        lighting.StartShow();
        return Respond(request, new ApiResponse(
            requestId, true, new ShowStateDto(lighting.ShowPlaying)));
    }

    /// <summary>
    /// Ends the show.
    /// </summary>
    /// <param name="request">
    /// Optional envelope so a client can supply a request id. An empty body
    /// still ends the show, matching the endpoint's previous behaviour.
    /// </param>
    [HttpPost("end")]
    public IActionResult End(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] EndShowRequest? request)
    {
        request ??= new EndShowRequest(null);
        string requestId = Normalize(request.RequestId);

        lighting.EndShow();
        return Respond(request, new ApiResponse(
            requestId, true, new ShowStateDto(lighting.ShowPlaying)));
    }

    /// <summary>
    /// Uses the supplied request id or generates one when it is blank.
    /// </summary>
    /// <param name="requestId"></param>
    private static string Normalize(string? requestId) =>
        string.IsNullOrWhiteSpace(requestId) ? Guid.NewGuid().ToString() : requestId;

    /// <summary>
    /// Logs the request/response pair, then returns it with HTTP 200.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="response"></param>
    private IActionResult Respond(ApiRequest request, ApiResponse response)
    {
        eventLog.EnqueueRequest(request, response, StatusCodes.Status200OK, registry.Version);
        return Ok(response);
    }
}
