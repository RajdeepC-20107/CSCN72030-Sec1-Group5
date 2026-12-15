using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Requests.Command;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace SCADAHMI_API.Controllers;

/// <summary>Lists detected physical audio output channels and controls their persistent EQ profiles.</summary>
[ApiController]
[Route("api/[controller]")]
public sealed class EqualizerController(CommandDispatcher dispatcher, DeviceRegistry registry, EventLogService eventLog) : ControllerBase
{
    /// <summary>Returns currently connected CoreAudio output channels and their saved EQ profiles.</summary>
    [HttpGet("outputs")]
    public ActionResult<IReadOnlyList<AudioOutputChannelDto>> GetOutputs() =>
        Ok(registry.GetDevicesOfType<AudioOutputChannel>().Select(AudioOutputChannelDto.From).ToArray());

    /// <summary>Persist and apply an EQ profile to one detected output channel.</summary>
    [HttpPut]
    public IActionResult Set([FromBody] SetEqualizerRequest request)
    {
        var response = dispatcher.Dispatch(request);
        int statusCode = response.Success ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest;
        eventLog.EnqueueRequest(request, response, statusCode, registry.Version);
        return response.Success ? Ok(response) : BadRequest(response);
    }
}
