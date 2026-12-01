namespace UnitTests;

using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Requests.Command;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

[TestClass]
public sealed class CommandDispatcherTests
{
    /// <summary>A request type the dispatcher does not know.</summary>
    private sealed record UnknownRequest(string? RequestId) : ApiRequest(RequestId);

    private static Lights NewLights(DeviceRegistry registry) =>
        LightsManager.CreateDevice(new CreateLightsArgs(null, null, 10, 20, 30), registry)!;

    [TestMethod]
    public void UnsupportedRequestFailsAndNamesTheType()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new UnknownRequest("r1"));

        Assert.IsFalse(response.Success);
        Assert.AreEqual("r1", response.RequestId);
        Assert.Contains("UnknownRequest", response.Error!);
    }

    [TestMethod]
    public void MissingRequestIdGetsAGeneratedOne()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new UnknownRequest(null));

        Assert.IsTrue(Guid.TryParse(response.RequestId, out _));
    }

    [TestMethod]
    public void BlankRequestIdGetsAGeneratedOne()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new UnknownRequest("   "));

        Assert.IsTrue(Guid.TryParse(response.RequestId, out _));
    }

    [TestMethod]
    public void SetLightsRgbChangesTheNamedLights()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        CommandDispatcher dispatcher = new(registry);

        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest(
            "r2", new SetLightsRGBPayload([lights.Guid], 1, 2, 3)));

        Assert.IsTrue(response.Success);
        Assert.AreEqual("r2", response.RequestId);
        Assert.AreEqual((byte)1, lights.Red);
        Assert.AreEqual((byte)2, lights.Green);
        Assert.AreEqual((byte)3, lights.Blue);
    }

    [TestMethod]
    public void SetLightsRgbWithNoGuidsFails()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest(
            "r3", new SetLightsRGBPayload([], 1, 2, 3)));

        Assert.IsFalse(response.Success);
        Assert.IsNotNull(response.Error);
    }

    [TestMethod]
    public void SetLightsRgbWithNoPayloadFails()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest("r4", null!));

        Assert.IsFalse(response.Success);
    }

    [TestMethod]
    public void SetLightsRgbWithAnUnknownGuidSucceedsAndChangesNothing()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        CommandDispatcher dispatcher = new(registry);
        int before = registry.Version;

        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest(
            "r5", new SetLightsRGBPayload([Guid.NewGuid()], 1, 2, 3)));

        Assert.IsTrue(response.Success);
        Assert.AreEqual((byte)10, lights.Red);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void SetLightsRgbIgnoresTheGuidOfADeviceThatIsNotLights()
    {
        DeviceRegistry registry = new();
        HelloDevice hello = HelloDeviceManager.CreateDevice(new(), registry)!;
        CommandDispatcher dispatcher = new(registry);
        int before = registry.Version;

        ApiResponse response = dispatcher.Dispatch(new SetLightsRGBRequest(
            "r6", new SetLightsRGBPayload([hello.Guid], 1, 2, 3)));

        Assert.IsTrue(response.Success);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void RenameDeviceRenamesTheNamedDevices()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        CommandDispatcher dispatcher = new(registry);

        ApiResponse response = dispatcher.Dispatch(new RenameDeviceRequest(
            "r7", new RenameDevicePayload(new() { { lights.Guid, "Ceiling" } })));

        Assert.IsTrue(response.Success);
        Assert.AreEqual("Ceiling", lights.Name);
    }

    [TestMethod]
    public void RenameDeviceWithEmptyNamesFails()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new RenameDeviceRequest(
            "r8", new RenameDevicePayload(new())));

        Assert.IsFalse(response.Success);
        Assert.IsNotNull(response.Error);
    }

    [TestMethod]
    public void RenameDeviceWithNoPayloadFails()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new RenameDeviceRequest("r9", null!));

        Assert.IsFalse(response.Success);
    }

    [TestMethod]
    public void RenameDeviceWithAnUnknownGuidSucceedsAndChangesNothing()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        CommandDispatcher dispatcher = new(registry);
        int before = registry.Version;

        ApiResponse response = dispatcher.Dispatch(new RenameDeviceRequest(
            "r10", new RenameDevicePayload(new() { { Guid.NewGuid(), "Ghost" } })));

        Assert.IsTrue(response.Success);
        Assert.AreEqual(nameof(Lights), lights.Name);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void SetHelloMessageChangesTheNamedDevice()
    {
        DeviceRegistry registry = new();
        HelloDevice hello = HelloDeviceManager.CreateDevice(new(), registry)!;
        CommandDispatcher dispatcher = new(registry);

        ApiResponse response = dispatcher.Dispatch(new SetHelloDeviceMessageRequest(
            "r11", new SetHelloDeviceMessagePayload(new() { { hello.Guid, "Hi there" } })));

        Assert.IsTrue(response.Success);
        Assert.AreEqual("Hi there", hello.Message);
    }

    [TestMethod]
    public void SetHelloMessageWithEmptyMessagesFails()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new SetHelloDeviceMessageRequest(
            "r12", new SetHelloDeviceMessagePayload(new())));

        Assert.IsFalse(response.Success);
    }

    [TestMethod]
    public void PrintHelloMessagesSucceedsEvenWithNoDevices()
    {
        CommandDispatcher dispatcher = new(new DeviceRegistry());

        ApiResponse response = dispatcher.Dispatch(new PrintHelloDeviceMessageRequest("r13"));

        Assert.IsTrue(response.Success);
        Assert.AreEqual("r13", response.RequestId);
    }
}
