using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Responses;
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
    [HttpPost("start")]
    public IActionResult Start()
    {
        show.Start();
        return Ok(new ApiResponse(Guid.NewGuid().ToString(), true, new ShowStateDto(show.Playing)));
    }

    /// <summary>
    /// Ends the show.
    /// </summary>
    [HttpPost("end")]
    public IActionResult End()
    {
        show.End();
        return Ok(new ApiResponse(Guid.NewGuid().ToString(), true, new ShowStateDto(show.Playing)));
    }
}
