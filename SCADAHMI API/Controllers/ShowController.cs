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
/// it starts and rise when something moves while it plays.
/// </summary>
/// <param name="show">The state that owns whether the show is playing.</param>
[Route("api/[controller]")]
[ApiController]
public class ShowController(ShowState show) : ControllerBase
{
    /// <summary>
    /// Whether the show is playing.
    /// </summary>
    [HttpGet]
    public IActionResult Get() =>
        Ok(new ShowStateDto(show.Playing));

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
        show.Start();
        return Ok(new ApiResponse(Guid.NewGuid().ToString(), true, new ShowStateDto(show.Playing)));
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
        show.End();
        return Ok(new ApiResponse(Guid.NewGuid().ToString(), true, new ShowStateDto(show.Playing)));
    }
}
