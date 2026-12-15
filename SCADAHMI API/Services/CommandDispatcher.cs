using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Requests.Command;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Translates transport envelopes into domain commands. Knows nothing
/// about HTTP or SignalR, so it can be reused by any client adapter.
/// </summary>
public sealed class CommandDispatcher(
    DeviceRegistry registry,
    MotionSenseableRegistry? senseables = null)
{
    private readonly MotionSenseableRegistry senseables = senseables ?? MotionSenseableRegistry.Instance;
    /// <summary>
    /// The method used to dispatch existing commands.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of a command dispatch.</returns>
    public ApiResponse Dispatch(ApiRequest request) => request switch
    {
        RenameDeviceRequest renameDevice =>
            RenameDevice(renameDevice),
        SetHelloDeviceMessageRequest setMessage => 
            SetHelloDeviceMessage(setMessage),
        PrintHelloDeviceMessageRequest printMessages => 
            PrintHelloDeviceMessages(printMessages),
        SetLightsRGBRequest lightsRGB => 
            SetLightsRGB(lightsRGB),
        SetLightsBrightnessRequest lightsBrightness =>
            SetLightsBrightness(lightsBrightness),
        SetSpeakerMaxVolumeRequest maxVolume =>
            SetSpeakerMaxVolume(maxVolume),
        SetSpeakerVolumeRequest volume =>
            SetSpeakerVolume(volume),
        RebalanceSpeakersRequest rebalance =>
            RebalanceSpeakers(rebalance),
        SetProjectorPowerRequest projectorPower =>
            SetProjectorPower(projectorPower),
        SetProjectorBrightnessRequest projectorBrightness =>
            SetProjectorBrightness(projectorBrightness),
        SetAirConditionerTargetRequest airConditionerTarget =>
            SetAirConditionerTarget(airConditionerTarget),
        SetSeatOccupiedRequest seatOccupied =>
            SetSeatOccupied(seatOccupied),
        SetEntranceDoorOpenRequest doorOpen =>
            SetEntranceDoorOpen(doorOpen),
        _ => 
            new ApiResponse(
                Normalize(request.RequestId),
                false,
                Error: $"Unsupported command request: {request.GetType().Name}"
            )
    };

    /// <summary>
    /// Dispatch the RenameDeviceCommand.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse RenameDevice(RenameDeviceRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.DeviceNames is null || request.Payload.DeviceNames.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or messages must not be empty.");
        }

        try
        {
            Dictionary<Guid, string> devices = request.Payload.DeviceNames
                .Where(entry => registry.GetDevice(entry.Key) is not null)
                .ToDictionary();

            IDeviceManager<Device, CreateDeviceArgs>.RenameDevice(
                new RenameDeviceCommandArgs(devices),
                registry
            );

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatch the SetHelloDeviceCommand.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetHelloDeviceMessage(SetHelloDeviceMessageRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Messages is null || request.Payload.Messages.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or messages must not be empty.");
        }

        try
        {
            IReadOnlyList<(HelloDevice, string)> devices = (
                from d in registry.GetDevicesOfType<HelloDevice>()
                where request.Payload.Messages.TryGetValue(d.Guid, out string? value)
                select (d, request.Payload.Messages[d.Guid])
            ).ToList();


            HelloDeviceManager.SetHelloDeviceMessages(
                devices.ToList(),
                registry
            );

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the PrintHelloDeviceCommand.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse PrintHelloDeviceMessages(PrintHelloDeviceMessageRequest request)
    {
        string requestId = Normalize(request.RequestId);

        try
        {
            HelloDeviceManager.PrintHelloDeviceMessages(
                registry
            );

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetLightsRGBCommand.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetLightsRGB(SetLightsRGBRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Lights is null || request.Payload.Lights.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or guids must not be empty.");
        }

        try
        {
            IReadOnlyList<Lights> lights = (
                from d in registry.GetDevicesOfType<Lights>()
                join entry in request.Payload.Lights 
                    on d.Guid equals entry
                select d
            ).ToList();


            LightsManager.SetLightsRGB(
                lights.ToList(),
                request.Payload.Red,
                request.Payload.Green,
                request.Payload.Blue,
                registry
            );

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetLightsBrightnessCommand. A level outside 0 to 100 is refused.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetLightsBrightness(SetLightsBrightnessRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Lights is null || request.Payload.Lights.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or guids must not be empty.");
        }

        if (!IsPercent(request.Payload.Brightness))
        {
            return new ApiResponse(requestId, false, Error: "The brightness must be from 0 to 100.");
        }

        try
        {
            List<(Lights, double)> lights = (
                from d in registry.GetDevicesOfType<Lights>()
                where request.Payload.Lights.Contains(d.Guid)
                select (d, request.Payload.Brightness)
            ).ToList();

            LightsManager.SetBrightness(lights, registry);

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetSpeakerMaxVolumeCommand.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetSpeakerMaxVolume(SetSpeakerMaxVolumeRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Speakers is null || request.Payload.Speakers.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or guids must not be empty.");
        }

        if (!IsPercent(request.Payload.MaxVolume))
        {
            return new ApiResponse(requestId, false, Error: "The maximum volume must be from 0 to 100.");
        }

        try
        {
            List<(StereoSpeaker, double)> speakers = (
                from d in registry.GetDevicesOfType<StereoSpeaker>()
                where request.Payload.Speakers.Contains(d.Guid)
                select (d, request.Payload.MaxVolume)
            ).ToList();

            StereoSpeakerManager.SetMaxVolume(speakers, registry);

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetSpeakerVolumeCommand.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetSpeakerVolume(SetSpeakerVolumeRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Speakers is null || request.Payload.Speakers.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or guids must not be empty.");
        }

        if (!double.IsFinite(request.Payload.Volume) || request.Payload.Volume < 0)
        {
            return new ApiResponse(requestId, false, Error: "The volume must be 0 or more.");
        }

        try
        {
            List<(StereoSpeaker, double)> speakers = (
                from d in registry.GetDevicesOfType<StereoSpeaker>()
                where request.Payload.Speakers.Contains(d.Guid)
                select (d, request.Payload.Volume)
            ).ToList();

            StereoSpeakerManager.SetVolume(speakers, registry);

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the RebalanceSpeakersCommand for the seats that are taken.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse RebalanceSpeakers(RebalanceSpeakersRequest request)
    {
        string requestId = Normalize(request.RequestId);

        try
        {
            return StereoSpeakerManager.RebalanceToTakenSeats(registry)
                ? new ApiResponse(requestId, true)
                : new ApiResponse(requestId, false, Error: "There are no speakers or no seat is taken.");
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetProjectorPowerCommand.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetProjectorPower(SetProjectorPowerRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Projectors is null || request.Payload.Projectors.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or guids must not be empty.");
        }

        try
        {
            List<(Projector, bool)> projectors = (
                from d in registry.GetDevicesOfType<Projector>()
                where request.Payload.Projectors.Contains(d.Guid)
                select (d, request.Payload.PowerOn)
            ).ToList();

            ProjectorManager.SetPower(projectors, registry);

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetProjectorBrightnessCommand. A brightness outside 0 to 100,
    /// or a projector that is off, is refused.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetProjectorBrightness(SetProjectorBrightnessRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Projectors is null || request.Payload.Projectors.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or guids must not be empty.");
        }

        if (!IsPercent(request.Payload.Brightness))
        {
            return new ApiResponse(requestId, false, Error: "The brightness must be from 0 to 100.");
        }

        try
        {
            List<Projector> projectors = (
                from d in registry.GetDevicesOfType<Projector>()
                where request.Payload.Projectors.Contains(d.Guid)
                select d
            ).ToList();

            if (projectors.Any(p => !p.PowerOn))
            {
                return new ApiResponse(requestId, false, Error: "The projector is off. Turn it on first.");
            }

            ProjectorManager.SetBrightness(
                projectors.Select(p => (p, request.Payload.Brightness)).ToList(),
                registry
            );

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetAirConditionerTargetCommand. A target outside the
    /// allowed range is refused.
    /// </summary>
    /// <param name="request"></param>
    /// <returns>An API response concerning the success or failure of the command dispatch.</returns>
    private ApiResponse SetAirConditionerTarget(SetAirConditionerTargetRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.AirConditioners is null || request.Payload.AirConditioners.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or guids must not be empty.");
        }

        double target = request.Payload.TargetTemperature;

        if (!double.IsFinite(target)
            || target < AirConditioner.MIN_TARGET_TEMPERATURE
            || target > AirConditioner.MAX_TARGET_TEMPERATURE)
        {
            return new ApiResponse(
                requestId,
                false,
                Error: $"The target must be from {AirConditioner.MIN_TARGET_TEMPERATURE} "
                    + $"to {AirConditioner.MAX_TARGET_TEMPERATURE} C.");
        }

        try
        {
            List<(AirConditioner, double)> conditioners = (
                from d in registry.GetDevicesOfType<AirConditioner>()
                where request.Payload.AirConditioners.Contains(d.Guid)
                select (d, target)
            ).ToList();

            AirConditionerManager.SetTargetTemperature(conditioners, registry);

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetSeatOccupiedCommand.
    /// </summary>
    private ApiResponse SetSeatOccupied(SetSeatOccupiedRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Seats is null || request.Payload.Seats.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or seats must not be empty.");
        }

        try
        {
            List<(Seat, bool)> seats = (
                from seat in senseables.GetAllOfType<Seat>()
                where request.Payload.Seats.TryGetValue(seat.Guid, out _)
                select (seat, request.Payload.Seats[seat.Guid])
            ).ToList();

            CommandBus.Publish(
                new SetSeatOccupiedCommand(),
                new SetSeatOccupiedCommandArgs(seats),
                senseables,
                registry
            );

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    /// <summary>
    /// Dispatches the SetEntranceDoorOpenCommand.
    /// </summary>
    private ApiResponse SetEntranceDoorOpen(SetEntranceDoorOpenRequest request)
    {
        string requestId = Normalize(request.RequestId);

        if (request.Payload?.Doors is null || request.Payload.Doors.Count == 0)
        {
            return new ApiResponse(requestId, false, Error: "payload and/or doors must not be empty.");
        }

        try
        {
            List<(EntranceDoor, bool)> doors = (
                from door in senseables.GetAllOfType<EntranceDoor>()
                where request.Payload.Doors.TryGetValue(door.Guid, out _)
                select (door, request.Payload.Doors[door.Guid])
            ).ToList();

            CommandBus.Publish(
                new SetEntranceDoorOpenCommand(),
                new SetEntranceDoorOpenCommandArgs(doors),
                senseables,
                registry
            );

            return new ApiResponse(requestId, true);
        }
        catch (Exception ex)
        {
            return new ApiResponse(requestId, false, Error: ex.Message);
        }
    }

    private static bool IsPercent(double value) =>
        double.IsFinite(value) && value is >= 0 and <= 100;

    /// <summary>
    /// Used to create a requestId if one is not already made.
    /// </summary>
    /// <param name="requestId"></param>
    /// <returns></returns>
    private static string Normalize(string? requestId) =>
        string.IsNullOrWhiteSpace(requestId) ? Guid.NewGuid().ToString() : requestId;
}
