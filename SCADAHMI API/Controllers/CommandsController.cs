using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Services;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Requests.Command;
using SCADAHMI_Project;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// The API controller for posting/publishing existing commands.
/// </summary>
/// <param name="dispatcher"></param>
/// <param name="registry"></param>
/// <param name="eventLog"></param>
[Route("api/[controller]")]
[ApiController]
public class CommandsController(
    CommandDispatcher dispatcher,
    DeviceRegistry registry,
    EventLogService eventLog,
    PlaybackStateService playbackState
) : ControllerBase
{
    [HttpPost("rename-device")]
    public IActionResult RenameDevice(RenameDeviceRequest request)
        => StandardDispatch(request);

    [HttpPost("set-message")]
    public IActionResult SetMessage(SetHelloDeviceMessageRequest request)
        => StandardDispatch(request);

    [HttpPost("print-messages")]
    public IActionResult PrintMessages(PrintHelloDeviceMessageRequest request)
        => StandardDispatch(request);

    [HttpPost("set-lights-rgb")]
    public IActionResult SetLightsRGB(SetLightsRGBRequest request)
        => StandardDispatch(request);

    [HttpPost("set-lights-brightness")]
    public IActionResult SetLightsBrightness(SetLightsBrightnessRequest request)
        => StandardDispatch(request);

    [HttpPost("set-max-volume")]
    public IActionResult SetSpeakerMaxVolume(SetSpeakerMaxVolumeRequest request)
        => StandardDispatch(request);

    [HttpPost("set-volume")]
    public IActionResult SetSpeakerVolume(SetSpeakerVolumeRequest request)
        => StandardDispatch(request);

    [HttpPost("set-projector-power")]
    public IActionResult SetProjectorPower(SetProjectorPowerRequest request)
        => StandardDispatch(request);

    [HttpPost("set-projector-brightness")]
    public IActionResult SetProjectorBrightness(SetProjectorBrightnessRequest request)
        => StandardDispatch(request);

    [HttpPost("set-ac-target")]
    public IActionResult SetAirConditionerTarget(SetAirConditionerTargetRequest request)
        => StandardDispatch(request);

    /// <summary>
    /// Controls playback (play, pause, toggle, next, previous, seek).
    /// A failure to actually control the player is reported as HTTP 400 with
    /// the reason in the response; success means the player did what was asked.
    /// </summary>
    [HttpPost("playback")]
    public IActionResult Playback(PlaybackCommandRequest request)
    {
        IActionResult result = StandardDispatch(request);

        // Tell SignalR clients right away instead of at the next one-second check.
        _ = Task.Run(() => playbackState.PublishIfChangedAsync());

        return result;
    }

    /// <summary>
    /// This method exists since every HttpPost was the same.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>HTTP OK if dispatch succeeds, HTTP BadRequest if not.</returns>
    private IActionResult StandardDispatch(ApiRequest request)
    {
        ApiResponse response = dispatcher.Dispatch(request);
        int statusCode = response.Success
            ? StatusCodes.Status200OK
            : StatusCodes.Status400BadRequest;

        eventLog.EnqueueRequest(request, response, statusCode, registry.Version);

        return response.Success ? Ok(response) : BadRequest(response);
    }
}
