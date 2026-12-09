using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Requests.Command;
using SCADAHMI_API.Contracts.Requests.CreateDevice;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace ApiTests.Unit;

/// <summary>
/// Test class for Services/CommandDispatcher.
/// Each possible command that can be dispatched for every device is 
/// contained in this test class. Mainly tests for the correctness of 
/// dispatch API responses, with some tests validating changes.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class CommandDispatcherTests
{
    /// <summary>
    /// Requesting a command that doesn't exist should
    /// return a failed dispatch response.
    /// </summary>
    [TestMethod]
    public void Dispatch_UnsupportedRequest_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());
        string expectedCommand = "unsupported";

        // Act
        ApiResponse response = dispatcher.Dispatch(new CreateDeviceRequest(expectedCommand, null));

        // Assert
        Assert.IsFalse(response.Success);
        Assert.AreEqual(expectedCommand, response.RequestId);
        StringAssert.Contains(response.Error, nameof(CreateDeviceRequest));
    }

    /// <summary>
    /// Dispatching a command without a preset request ID should
    /// generate a request ID automatically.
    /// </summary>
    [TestMethod]
    public void Dispatch_BlankRequestId_GeneratesOne()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new PrintHelloDeviceMessageRequest("   "));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.IsTrue(Guid.TryParse(response.RequestId, out _));
    }

    /// <summary>
    /// Dispatching a command with a preset request ID should
    /// use that same request ID provided in the response.
    /// </summary>
    [TestMethod]
    public void Dispatch_SuppliedRequestId_IsEchoed()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());
        string expectedRequestId = "request-123";

        // Act
        ApiResponse response = dispatcher.Dispatch(new PrintHelloDeviceMessageRequest(expectedRequestId));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedRequestId, response.RequestId);
    }

    /// <summary>
    /// Dispatching a SetHelloDeviceMessageRequest with a null payload should
    /// return a failed dispatch response.
    /// </summary>
    [TestMethod]
    public void SetHelloDeviceMessage_NullPayload_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());
        string expectedEmptyPayloadError = "must not be empty"; //Used in assert

        // Act
        ApiResponse response = dispatcher.Dispatch(
            new SetHelloDeviceMessageRequest("id", null!));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, expectedEmptyPayloadError);
    }

    /// <summary>
    /// Dispatching a SetHelloDeviceMessageRequest without any devices in
    /// the payload should return a failed dispatch response.
    /// </summary>
    [TestMethod]
    public void SetHelloDeviceMessage_EmptyMessages_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());
        string expectedEmptyPayloadError = "must not be empty"; //Used in assert

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetHelloDeviceMessageRequest(
            "id",
            new SetHelloDeviceMessagePayload([])));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, expectedEmptyPayloadError);
    }

    /// <summary>
    /// Dispatching a SetHelloDeviceMessageRequest should only update
    /// the devices that are specified.
    /// </summary>
    [TestMethod]
    public void SetHelloDeviceMessage_UpdatesOnlyMatchingDevices()
    {
        // Arrange
        DeviceRegistry registry = new();
        HelloDevice first = new();
        HelloDevice second = new();
        registry.Subscribe(first);
        registry.Subscribe(second);
        CommandDispatcher dispatcher = new(registry);
        string expectedFirstMessage = "first";
        string secondMessage = "missing"; //Used in assert

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetHelloDeviceMessageRequest(
            "id",
            new SetHelloDeviceMessagePayload(new Dictionary<Guid, string>
            {
                [first.Guid] = expectedFirstMessage,
                [Guid.NewGuid()] = secondMessage
            })));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedFirstMessage, first.Message);
        Assert.AreNotEqual(secondMessage, second.Message);
    }

    /// <summary>
    /// Dispatching a SetHelloDeviceMessageRequest where none of the
    /// GUIDs match a HelloDevice should return a successful dispatch response.
    /// </summary>
    [TestMethod]
    public void SetHelloDeviceMessage_NoMatchingDevices_StillSucceeds()
    {
        // Arrange
        DeviceRegistry registry = new();
        registry.Subscribe(new HelloDevice());
        int versionBefore = registry.Version; //Used in assert
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetHelloDeviceMessageRequest(
            "id",
            new SetHelloDeviceMessagePayload(new Dictionary<Guid, string>
            {
                [Guid.NewGuid()] = "missing"
            })));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// Dispatching a RenameDeviceRequest should rename registered
    /// devices of any type.
    /// </summary>
    [TestMethod]
    public void RenameDevice_RenamesRegisteredDevices()
    {
        // Arrange
        DeviceRegistry registry = new();
        HelloDevice hello = new();
        Lights lights = new();
        registry.Subscribe(hello);
        registry.Subscribe(lights);
        CommandDispatcher dispatcher = new(registry);
        string expectedHelloName = "Hello renamed";
        string expectedLightsName = "Lights renamed";

        // Act
        ApiResponse response = dispatcher.Dispatch(new RenameDeviceRequest(
            "id",
            new RenameDevicePayload(new Dictionary<Guid, string>
            {
                [hello.Guid] = expectedHelloName,
                [lights.Guid] = expectedLightsName
            })));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedHelloName, hello.Name);
        Assert.AreEqual(expectedLightsName, lights.Name);
    }

    /// <summary>
    /// Dispatching a RenameDeviceRequest where no device is successfully
    /// specified should return a successful dispatch response.
    /// </summary>
    [TestMethod]
    public void RenameDevice_UnknownGuidsOnly_StillSucceeds()
    {
        // Arrange
        DeviceRegistry registry = new();
        registry.Subscribe(new HelloDevice());
        int versionBefore = registry.Version; //Used in assert
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new RenameDeviceRequest(
            "id",
            new RenameDevicePayload(new Dictionary<Guid, string>
            {
                [Guid.NewGuid()] = "missing"
            })));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// Dispatching a RenameDeviceRequest where the name of an existing
    /// device does not change should not increment the registry version and
    /// return a successful dispatch response.
    /// </summary>
    [TestMethod]
    public void RenameDevice_UnchangedName_DoesNotBumpVersion()
    {
        // Arrange
        DeviceRegistry registry = new();
        HelloDevice hello = new();
        registry.Subscribe(hello);
        int versionBefore = registry.Version; //Used in assert
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new RenameDeviceRequest(
            "id",
            new RenameDevicePayload(new Dictionary<Guid, string>
            {
                [hello.Guid] = hello.Name
            })));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// Dispatching a PrintHelloDeviceMessageRequest with no
    /// HelloDevices should return a successful dispatch response.
    /// </summary>
    [TestMethod]
    public void PrintMessages_SucceedsWithNoDevices()
    {
        // Arrange
        DeviceRegistry registry = new();
        int versionBefore = registry.Version; //Used in assert
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new PrintHelloDeviceMessageRequest("id"));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// Dispatching a SetLightsRGBRequest with no devices specified should
    /// return a failed dispatch response.
    /// </summary>
    [TestMethod]
    public void SetLightsRGB_EmptyList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());
        string expectedEmptyPayloadError = "must not be empty";

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest(
            "id",
            new SetLightsRGBPayload([], 1, 2, 3)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, expectedEmptyPayloadError);
    }

    /// <summary>
    /// Dispatching a SetLightsRGBRequest with 1 or 2 of the
    /// RGB fields null in the payload leaves its unchanged.
    /// </summary>
    [TestMethod]
    public void SetLightsRGB_ChangesOnlySuppliedChannels()
    {
        // Arrange
        DeviceRegistry registry = new();
        Lights lights1 = new();
        Lights lights2 = new();
        registry.Subscribe(lights1);
        registry.Subscribe(lights2);
        CommandDispatcher dispatcher = new(registry);
        byte expectedChange = 1;
        byte expectedDefault = 255;

        // Act
        ApiResponse response1 = dispatcher.Dispatch(new SetLightsRGBRequest(
            "id",
            new SetLightsRGBPayload([lights1.Guid], expectedChange, null, null)));
        ApiResponse response2 = dispatcher.Dispatch(new SetLightsRGBRequest(
            "id",
            new SetLightsRGBPayload([lights2.Guid], null, expectedChange, expectedChange)));

        // Assert
        // Both dispatches succeeded.
        Assert.IsTrue(response1.Success);
        Assert.IsTrue(response2.Success);

        // Only the supplied red channel changed on the first device.
        Assert.AreEqual(expectedChange, lights1.Red);
        Assert.AreEqual(expectedDefault, lights1.Green);
        Assert.AreEqual(expectedDefault, lights1.Blue);

        // Only the supplied green and blue channels changed on the second device.
        Assert.AreEqual(expectedDefault, lights2.Red);
        Assert.AreEqual(expectedChange, lights2.Green);
        Assert.AreEqual(expectedChange, lights2.Blue);
    }

    /// <summary>
    /// Dispatching a SetLightsRGBRequest with all RGB fields null should
    /// not increment the registry version and return a successful
    /// dispatch response.
    /// </summary>
    [TestMethod]
    public void SetLightsRGB_AllChannelsNull_IsANoOp()
    {
        // Arrange
        DeviceRegistry registry = new();
        Lights lights = new();
        registry.Subscribe(lights);
        int versionBefore = registry.Version; //Used in assert
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest(
            "id",
            new SetLightsRGBPayload([lights.Guid], null, null, null)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// Dispatching a SetLightsRGBRequest where no GUIDs match a subscribed
    /// Lights should return a successful dispatch response.
    /// </summary>
    [TestMethod]
    public void SetLightsRGB_UnknownGuidsOnly_StillSucceeds()
    {
        // Arrange
        DeviceRegistry registry = new();
        registry.Subscribe(new Lights());
        int versionBefore = registry.Version; //Used in assert
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest(
            "id",
            new SetLightsRGBPayload([Guid.NewGuid()], 1, null, null)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// Dispatching a SetLightsBrightnessRequest should update the target
    /// brightness of each subscribed light.
    /// </summary>
    [TestMethod]
    public void SetLightsBrightness_UpdatesTheTarget()
    {
        // Arrange
        DeviceRegistry registry = new();
        Lights lights = new();
        registry.Subscribe(lights);
        CommandDispatcher dispatcher = new(registry);
        double expectedBrightness = 40;

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetLightsBrightnessRequest(
            "id",
            new SetLightsBrightnessPayload([lights.Guid], expectedBrightness)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Dispatching a SetLightsBrightnessRequest outside 0 to 100 should fail
    /// and leave the target unchanged.
    /// </summary>
    /// <param name="brightness">The rejected brightness.</param>
    [TestMethod]
    [DataRow(-1.0)]
    [DataRow(101.0)]
    [DataRow(double.NaN)]
    public void SetLightsBrightness_OutOfRange_ReturnsFailure(double brightness)
    {
        // Arrange
        DeviceRegistry registry = new();
        Lights lights = new();
        registry.Subscribe(lights);
        CommandDispatcher dispatcher = new(registry);
        double expectedBrightness = lights.TargetBrightness; //Used in assert

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetLightsBrightnessRequest(
            "id",
            new SetLightsBrightnessPayload([lights.Guid], brightness)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "0 to 100");
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Dispatching a SetLightsBrightnessRequest with no lights should fail.
    /// </summary>
    [TestMethod]
    public void SetLightsBrightness_EmptyList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetLightsBrightnessRequest(
            "id",
            new SetLightsBrightnessPayload([], 40)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetLightsBrightnessRequest with a null GUID list should
    /// fail.
    /// </summary>
    [TestMethod]
    public void SetLightsBrightness_NullGuidList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetLightsBrightnessRequest(
            "id",
            new SetLightsBrightnessPayload(null!, 40)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetSpeakerMaxVolumeRequest should update the maximum and
    /// turn down a speaker that was louder than the new maximum.
    /// </summary>
    [TestMethod]
    public void SetSpeakerMaxVolume_UpdatesTheMaximumAndClampsTheVolume()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker speaker = new() { MaxVolume = 100, Volume = 80 };
        registry.Subscribe(speaker);
        CommandDispatcher dispatcher = new(registry);
        double expectedMaxVolume = 50;

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerMaxVolumeRequest(
            "id",
            new SetSpeakerMaxVolumePayload([speaker.Guid], expectedMaxVolume)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedMaxVolume, speaker.MaxVolume);
        Assert.AreEqual(expectedMaxVolume, speaker.Volume);
    }

    /// <summary>
    /// Dispatching a SetSpeakerMaxVolumeRequest outside 0 to 100 should fail.
    /// </summary>
    /// <param name="maxVolume">The rejected maximum volume.</param>
    [TestMethod]
    [DataRow(-1.0)]
    [DataRow(101.0)]
    [DataRow(double.NaN)]
    public void SetSpeakerMaxVolume_OutOfRange_ReturnsFailure(double maxVolume)
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker speaker = new();
        registry.Subscribe(speaker);
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerMaxVolumeRequest(
            "id",
            new SetSpeakerMaxVolumePayload([speaker.Guid], maxVolume)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "0 to 100");
        Assert.AreEqual(100, speaker.MaxVolume);
    }

    /// <summary>
    /// Dispatching a SetSpeakerMaxVolumeRequest with an empty GUID list should
    /// fail.
    /// </summary>
    [TestMethod]
    public void SetSpeakerMaxVolume_EmptyList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerMaxVolumeRequest(
            "id",
            new SetSpeakerMaxVolumePayload([], 50)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetSpeakerMaxVolumeRequest with a null GUID list should
    /// fail.
    /// </summary>
    [TestMethod]
    public void SetSpeakerMaxVolume_NullGuidList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerMaxVolumeRequest(
            "id",
            new SetSpeakerMaxVolumePayload(null!, 50)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetSpeakerVolumeRequest above the maximum should hold the
    /// volume at the maximum.
    /// </summary>
    [TestMethod]
    public void SetSpeakerVolume_ClampsToTheMaximum()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker speaker = new() { MaxVolume = 40 };
        registry.Subscribe(speaker);
        CommandDispatcher dispatcher = new(registry);
        double expectedVolume = speaker.MaxVolume;

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerVolumeRequest(
            "id",
            new SetSpeakerVolumePayload([speaker.Guid], 80)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedVolume, speaker.Volume);
    }

    /// <summary>
    /// Dispatching a SetSpeakerVolumeRequest with a negative volume should
    /// fail and leave the volume unchanged.
    /// </summary>
    [TestMethod]
    public void SetSpeakerVolume_Negative_ReturnsFailure()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker speaker = new();
        registry.Subscribe(speaker);
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerVolumeRequest(
            "id",
            new SetSpeakerVolumePayload([speaker.Guid], -1)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "0 or more");
        Assert.AreEqual(0, speaker.Volume);
    }

    /// <summary>
    /// Dispatching a SetSpeakerVolumeRequest with an empty GUID list should
    /// fail.
    /// </summary>
    [TestMethod]
    public void SetSpeakerVolume_EmptyList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerVolumeRequest(
            "id",
            new SetSpeakerVolumePayload([], 50)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetSpeakerVolumeRequest with a null GUID list should fail.
    /// </summary>
    [TestMethod]
    public void SetSpeakerVolume_NullGuidList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetSpeakerVolumeRequest(
            "id",
            new SetSpeakerVolumePayload(null!, 50)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetProjectorPowerRequest should update the power state.
    /// </summary>
    [TestMethod]
    public void SetProjectorPower_UpdatesThePower()
    {
        // Arrange
        DeviceRegistry registry = new();
        Projector projector = new();
        registry.Subscribe(projector);
        CommandDispatcher dispatcher = new(registry);

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorPowerRequest(
            "id",
            new SetProjectorPowerPayload([projector.Guid], true)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.IsTrue(projector.PowerOn);
    }

    /// <summary>
    /// Dispatching a SetProjectorPowerRequest with an empty GUID list should
    /// fail.
    /// </summary>
    [TestMethod]
    public void SetProjectorPower_EmptyList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorPowerRequest(
            "id",
            new SetProjectorPowerPayload([], true)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetProjectorPowerRequest with a null GUID list should
    /// fail.
    /// </summary>
    [TestMethod]
    public void SetProjectorPower_NullGuidList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorPowerRequest(
            "id",
            new SetProjectorPowerPayload(null!, true)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetProjectorBrightnessRequest to a projector that is on
    /// should update its target brightness.
    /// </summary>
    [TestMethod]
    public void SetProjectorBrightness_WhenOn_UpdatesTheTarget()
    {
        // Arrange
        DeviceRegistry registry = new();
        Projector projector = new() { PowerOn = true };
        registry.Subscribe(projector);
        CommandDispatcher dispatcher = new(registry);
        double expectedBrightness = 55;

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorBrightnessRequest(
            "id",
            new SetProjectorBrightnessPayload([projector.Guid], expectedBrightness)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
    }

    /// <summary>
    /// Dispatching a SetProjectorBrightnessRequest while the projector is off
    /// should fail and leave the target unchanged.
    /// </summary>
    [TestMethod]
    public void SetProjectorBrightness_WhenOff_ReturnsFailure()
    {
        // Arrange
        DeviceRegistry registry = new();
        Projector projector = new();
        registry.Subscribe(projector);
        CommandDispatcher dispatcher = new(registry);
        double expectedBrightness = projector.TargetBrightness; //Used in assert

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorBrightnessRequest(
            "id",
            new SetProjectorBrightnessPayload([projector.Guid], 55)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "off");
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
    }

    /// <summary>
    /// Dispatching a SetProjectorBrightnessRequest outside 0 to 100 should
    /// fail and leave the target unchanged.
    /// </summary>
    [TestMethod]
    public void SetProjectorBrightness_OutOfRange_ReturnsFailure()
    {
        // Arrange
        DeviceRegistry registry = new();
        Projector projector = new() { PowerOn = true };
        registry.Subscribe(projector);
        CommandDispatcher dispatcher = new(registry);
        double expectedBrightness = projector.TargetBrightness; //Used in assert

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorBrightnessRequest(
            "id",
            new SetProjectorBrightnessPayload([projector.Guid], 101)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "0 to 100");
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
    }

    /// <summary>
    /// Dispatching a SetProjectorBrightnessRequest with an empty GUID list
    /// should fail.
    /// </summary>
    [TestMethod]
    public void SetProjectorBrightness_EmptyList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorBrightnessRequest(
            "id",
            new SetProjectorBrightnessPayload([], 55)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetProjectorBrightnessRequest with a null GUID list should
    /// fail.
    /// </summary>
    [TestMethod]
    public void SetProjectorBrightness_NullGuidList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetProjectorBrightnessRequest(
            "id",
            new SetProjectorBrightnessPayload(null!, 55)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetAirConditionerTargetRequest in range should update the
    /// target temperature.
    /// </summary>
    [TestMethod]
    public void SetAirConditionerTarget_UpdatesTheTarget()
    {
        // Arrange
        DeviceRegistry registry = new();
        AirConditioner airConditioner = new();
        registry.Subscribe(airConditioner);
        CommandDispatcher dispatcher = new(registry);
        double expectedTarget = 19;

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetAirConditionerTargetRequest(
            "id",
            new SetAirConditionerTargetPayload([airConditioner.Guid], expectedTarget)));

        // Assert
        Assert.IsTrue(response.Success);
        Assert.AreEqual(expectedTarget, airConditioner.TargetTemperature);
    }

    /// <summary>
    /// Dispatching a SetAirConditionerTargetRequest outside 16 to 30 C should
    /// fail and leave the target unchanged.
    /// </summary>
    /// <param name="target">The rejected target temperature.</param>
    [TestMethod]
    [DataRow(15.9)]
    [DataRow(30.1)]
    [DataRow(double.NaN)]
    public void SetAirConditionerTarget_OutOfRange_ReturnsFailure(double target)
    {
        // Arrange
        DeviceRegistry registry = new();
        AirConditioner airConditioner = new();
        registry.Subscribe(airConditioner);
        CommandDispatcher dispatcher = new(registry);
        double expectedTarget = airConditioner.TargetTemperature; //Used in assert

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetAirConditionerTargetRequest(
            "id",
            new SetAirConditionerTargetPayload([airConditioner.Guid], target)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "16");
        Assert.AreEqual(expectedTarget, airConditioner.TargetTemperature);
    }

    /// <summary>
    /// Dispatching a SetAirConditionerTargetRequest with no air conditioners
    /// should fail.
    /// </summary>
    [TestMethod]
    public void SetAirConditionerTarget_EmptyList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetAirConditionerTargetRequest(
            "id",
            new SetAirConditionerTargetPayload([], 21)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }

    /// <summary>
    /// Dispatching a SetAirConditionerTargetRequest with a null GUID list
    /// should fail.
    /// </summary>
    [TestMethod]
    public void SetAirConditionerTarget_NullGuidList_ReturnsFailure()
    {
        // Arrange
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        // Act
        ApiResponse response = dispatcher.Dispatch(new SetAirConditionerTargetRequest(
            "id",
            new SetAirConditionerTargetPayload(null!, 21)));

        // Assert
        Assert.IsFalse(response.Success);
        StringAssert.Contains(response.Error, "must not be empty");
    }
}
