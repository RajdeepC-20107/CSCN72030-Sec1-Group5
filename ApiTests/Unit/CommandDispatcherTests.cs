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
}
