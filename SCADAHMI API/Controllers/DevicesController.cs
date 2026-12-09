using Microsoft.AspNetCore.Mvc;
using SCADAHMI_Project;
using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Contracts.Requests.CreateDevice;
using SCADAHMI_API.Services;
using SCADAHMI_API.Contracts.Requests.RemoveDevice;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// The API controller for creating, removing, and getting devices
/// and current device state.
/// </summary>
/// <param name="registry"></param>
/// <param name="eventLog"></param>
[Route("api/[controller]")]
[ApiController]
public class DevicesController(
    DeviceRegistry registry,
    EventLogService eventLog
) : ControllerBase
{
    /// <summary>
    /// Create a device of specified type.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>
    /// HTTP 200 Ok 
    /// or HTTP 400 Bad Request upon an unsupported or invalid payload.
    /// </returns>
    [HttpPost("create")]
    public IActionResult Create(CreateDeviceRequest request)
    {
        string requestId = string.IsNullOrWhiteSpace(request.RequestId)
            ? Guid.NewGuid().ToString()
            : request.RequestId;

        // The payload's $type discriminator decides which domain manager runs.
        Device? device = request.Payload switch
        {
            CreateHelloDevicePayload hello => HelloDeviceManager.CreateDevice(
                new CreateHelloDeviceArgs(hello.Message), registry
            ),
            CreateLightsPayload lights => LightsManager.CreateDevice(
                new CreateLightsArgs(
                    lights.MinimumBrightness, lights.MaximumBrightness,
                    lights.Red, lights.Green, lights.Blue
                ), registry
            ),
            CreateStereoSpeakerPayload speaker => TryParsePosition(speaker.Position, out StereoSpeaker.SpeakerPosition position)
                ? StereoSpeakerManager.CreateDevice(
                    new CreateStereoSpeakerArgs(position, speaker.MaxVolume), registry
                )
                : null,
            CreateProjectorPayload => ProjectorManager.CreateDevice(
                new CreateProjectorArgs(), registry
            ),
            CreateAirConditionerPayload ac => AirConditionerManager.CreateDevice(
                new CreateAirConditionerArgs(ac.TargetTemperature), registry
            ),
            CreateMotionSensorPayload => MotionSensorManager.CreateDevice(
                new CreateMotionSensorArgs(), registry
            ),
            _ => null
        };

        if (device is null)
        {
            return Respond(request, new ApiResponse(
                requestId,
                false,
                Error: "Unsupported or invalid device payload."),
                StatusCodes.Status400BadRequest);
        }

        // Subscribing already bumped the registry version, which raises
        // DeviceRegistry.Changed and pushes a fresh snapshot to all SignalR clients.
        return Respond(request, new ApiResponse(
            requestId,
            true,
            DeviceStateDtoFactory.Create(device)),
            StatusCodes.Status200OK);
    }

    /// <summary>
    /// Remove a device of specified type.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>
    /// HTTP 200 Ok, 
    /// HTTP 400 Bad Request upon an unsupported or lack of payload, 
    /// or HTTP 404 Not Found if no device was removed.
    /// </returns>
    [HttpPost("remove")]
    public IActionResult Remove(RemoveDeviceRequest request)
    {
        string requestId = string.IsNullOrWhiteSpace(request.RequestId)
            ? Guid.NewGuid().ToString()
            : request.RequestId;

        if (request.Payload is null)
        {
            return Respond(request, new ApiResponse(
                requestId, false, Error: "A removal payload is required."),
                StatusCodes.Status400BadRequest);
        }

        // The payload's $type discriminator decides which domain manager runs.
        bool? removed = request.Payload switch
        {
            RemoveHelloDevicePayload hello => HelloDeviceManager.RemoveDevice(hello.Guid, registry),
            RemoveLightsPayload lights => LightsManager.RemoveDevice(lights.Guid, registry),
            RemoveStereoSpeakerPayload speaker => StereoSpeakerManager.RemoveDevice(speaker.Guid, registry),
            RemoveProjectorPayload projector => ProjectorManager.RemoveDevice(projector.Guid, registry),
            RemoveAirConditionerPayload ac => AirConditionerManager.RemoveDevice(ac.Guid, registry),
            RemoveMotionSensorPayload sensor => MotionSensorManager.RemoveDevice(sensor.Guid, registry),
            _ => null
        };

        if (removed is null)
        {
            return Respond(request, new ApiResponse(
                requestId, 
                false, 
                Error: "Unsupported device payload type."),
                StatusCodes.Status400BadRequest);
        }

        if (removed is false)
        {
            return Respond(request, new ApiResponse(
                requestId,
                false,
                Error: $"No device of specified type with GUID '{request.Payload.Guid}' is registered."),
                StatusCodes.Status404NotFound);
        }

        // Unsubscribing already bumped the registry version, which raises
        // DeviceRegistry.Changed and pushes a fresh snapshot to all SignalR clients.
        return Respond(request, new ApiResponse(
            requestId,
            true),
            StatusCodes.Status200OK);
    }

    /// <summary>
    /// Get the changes in device registry version since the version specified.
    /// </summary>
    /// <param name="since"></param>
    /// <returns>HTTP 200 Ok or HTTP 304 Not Modified</returns>
    [HttpGet]
    public IActionResult Get([FromQuery] int since = 0)
    {
        // A client that has never fetched a snapshot (since == 0) always
        // gets the full state; otherwise 304 means "nothing changed".
        if (since > 0 && since >= registry.Version) 
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return Ok(DeviceSnapshotFactory.Create(registry, registry.Version));
    }

    /// <summary>
    /// Parses a speaker position by name ("FrontLeft", "Center", ...).
    /// A missing position defaults to FrontLeft; numbers and comma-separated
    /// combinations are rejected.
    /// </summary>
    private static bool TryParsePosition(string? text, out StereoSpeaker.SpeakerPosition position)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            position = StereoSpeaker.SpeakerPosition.FrontLeft;
            return true;
        }

        string trimmed = text.Trim();
        position = default;

        // Enum.TryParse also accepts numeric strings and comma-separated
        // combinations, so require exactly one defined position name.
        return !char.IsAsciiDigit(trimmed[0])
            && Enum.TryParse(trimmed, ignoreCase: true, out position)
            && Enum.IsDefined(position)
            && string.Equals(Enum.GetName(position), trimmed, StringComparison.OrdinalIgnoreCase);
    }
    
    /// Logs the request/response pair, then returns the response with the given status.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="response"></param>
    /// <param name="statusCode"></param>
    /// <returns></returns>
    private IActionResult Respond(ApiRequest request, ApiResponse response, int statusCode)
    {
        eventLog.EnqueueRequest(request, response, statusCode, registry.Version);
        return StatusCode(statusCode, response);
    }
}
