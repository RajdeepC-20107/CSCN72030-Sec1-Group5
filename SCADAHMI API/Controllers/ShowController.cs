using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_Project;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// Starts and ends the show. The automatic lights follow it: they dim when
/// it starts and rise when someone moves while it plays.
/// </summary>
/// <param name="lighting"></param>
[Route("api/[controller]")]
[ApiController]
public class ShowController(LightingAutomation lighting) : ControllerBase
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
    [HttpPost("start")]
    public IActionResult Start()
    {
        lighting.StartShow();
        return Ok(new ApiResponse(Guid.NewGuid().ToString(), true, new ShowStateDto(lighting.ShowPlaying)));
    }

    /// <summary>
    /// Ends the show.
    /// </summary>
    [HttpPost("end")]
    public IActionResult End()
    {
        lighting.EndShow();
        return Ok(new ApiResponse(Guid.NewGuid().ToString(), true, new ShowStateDto(lighting.ShowPlaying)));
    }
}
