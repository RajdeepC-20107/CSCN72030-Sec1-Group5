using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Contracts.Requests.CreateMotionSenseable;
using SCADAHMI_API.Contracts.Requests.RemoveMotionSenseable;
using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// The API controller for creating, removing, and getting non-device objects
/// that motion sensors can observe.
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class MotionSenseableController(
    MotionSenseableRegistry registry,
    DeviceRegistry deviceRegistry,
    DeviceStateNotifier notifier,
    EventLogService eventLog
) : ControllerBase
{
    /// <summary>
    /// Create a motion-senseable object of the specified type.
    /// </summary>
    [HttpPost("create")]
    public IActionResult Create(CreateMotionSenseableRequest request)
    {
        string requestId = string.IsNullOrWhiteSpace(request.RequestId)
            ? Guid.NewGuid().ToString()
            : request.RequestId;

        IMotionSenseable? senseable = request.Payload switch
        {
            CreateSeatPayload seat => SeatManager.CreateSeat(
                new CreateSeatArgs(seat.Position), registry),
            CreateEntranceDoorPayload door => EntranceDoorManager.CreateEntranceDoor(
                new CreateEntranceDoorArgs(door.Opened), registry),
            _ => null
        };

        if (senseable is null)
        {
            return Respond(request, new ApiResponse(
                requestId,
                false,
                Error: "Unsupported or invalid motion-senseable payload."),
                StatusCodes.Status400BadRequest);
        }

        return Respond(request, new ApiResponse(
            requestId,
            true,
            MotionSenseableStateDtoFactory.Create(senseable)),
            StatusCodes.Status200OK);
    }

    /// <summary>
    /// Remove a motion-senseable object of the specified type.
    /// </summary>
    [HttpPost("remove")]
    public IActionResult Remove(RemoveMotionSenseableRequest request)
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

        bool? removed = request.Payload switch
        {
            RemoveSeatPayload seat => SeatManager.RemoveSeat(seat.Guid, registry),
            RemoveEntranceDoorPayload door => EntranceDoorManager.RemoveEntranceDoor(door.Guid, registry),
            _ => null
        };

        if (removed is null)
        {
            return Respond(request, new ApiResponse(
                requestId,
                false,
                Error: "Unsupported motion-senseable payload type."),
                StatusCodes.Status400BadRequest);
        }

        if (removed is false)
        {
            return Respond(request, new ApiResponse(
                requestId,
                false,
                Error: $"No motion-senseable object of specified type with GUID '{request.Payload.Guid}' is registered."),
                StatusCodes.Status404NotFound);
        }

        return Respond(request, new ApiResponse(
            requestId,
            true),
            StatusCodes.Status200OK);
    }

    /// <summary>
    /// Assign a motion-senseable object to a motion sensor.
    /// </summary>
    [HttpPost("observe")]
    public IActionResult Observe(ObserveMotionSenseableRequest request)
    {
        string requestId = string.IsNullOrWhiteSpace(request.RequestId)
            ? Guid.NewGuid().ToString()
            : request.RequestId;

        MotionSensor? sensor = deviceRegistry.GetDeviceOfType<MotionSensor>(request.SensorGuid);
        if (sensor is null)
        {
            return Respond(request, new ApiResponse(requestId, false, Error: $"No motion sensor with GUID '{request.SensorGuid}' is registered."), StatusCodes.Status404NotFound);
        }

        bool ok = MotionSensorManager.ObserveSenseable(sensor, request.SenseableGuid, deviceRegistry, registry);
        if (!ok)
        {
            return Respond(request, new ApiResponse(requestId, false, Error: "Could not observe the requested object (missing object or already observed)."), StatusCodes.Status400BadRequest);
        }

        deviceRegistry.MarkChanged(); // sensor observed set changed; publish snapshot
        return Respond(request, new ApiResponse(requestId, true), StatusCodes.Status200OK);
    }

    /// <summary>
    /// Remove a motion-senseable object assignment from a motion sensor.
    /// </summary>
    [HttpPost("stop-observing")]
    public IActionResult StopObserving(StopObservingMotionSenseableRequest request)
    {
        string requestId = string.IsNullOrWhiteSpace(request.RequestId)
            ? Guid.NewGuid().ToString()
            : request.RequestId;

        MotionSensor? sensor = deviceRegistry.GetDeviceOfType<MotionSensor>(request.SensorGuid);
        if (sensor is null)
        {
            return Respond(request, new ApiResponse(requestId, false, Error: $"No motion sensor with GUID '{request.SensorGuid}' is registered."), StatusCodes.Status404NotFound);
        }

        bool ok = MotionSensorManager.StopObservingSenseable(sensor, request.SenseableGuid, deviceRegistry);
        if (!ok)
        {
            return Respond(request, new ApiResponse(requestId, false, Error: "Could not stop observing the requested object."), StatusCodes.Status400BadRequest);
        }

        deviceRegistry.MarkChanged();
        return Respond(request, new ApiResponse(requestId, true), StatusCodes.Status200OK);
    }

    /// <summary>
    /// Get all registered motion-senseable objects.
    /// </summary>
    [HttpGet]
    public IActionResult Get()
    {
        IReadOnlyList<object> items = registry.GetAll()
            .Select(MotionSenseableStateDtoFactory.Create)
            .Cast<object>()
            .ToList();
        return Ok(items);
    }

    private IActionResult Respond(ApiRequest request, ApiResponse response, int statusCode)
    {
        eventLog.EnqueueRequest(request, response, statusCode, notifier.Version);
        return StatusCode(statusCode, response);
    }
}
