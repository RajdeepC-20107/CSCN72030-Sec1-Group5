using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Services;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// Reports what the player is doing. Commands that control it go to
/// POST /api/commands/playback; the same state is also pushed over SignalR.
/// </summary>
/// <param name="x"></param>
[Route("api/[controller]")]
[ApiController]
public class PlaybackController(PlaybackStateService playbackState) : ControllerBase
{
    /// <summary>
    /// The current playback state.
    /// </summary>
    /// <returns>
    /// HTTP 200 Ok. When playback control is not working here, the body's
    /// "status" and "error" say why.
    /// </returns>
    [HttpGet]
    public IActionResult Get() => Ok(playbackState.GetState());
}
