namespace UnitTests;

using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Requests.Command;
using SCADAHMI_API.Contracts.Requests.CreateDevice;
using SCADAHMI_API.Contracts.Requests.RemoveDevice;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Controllers;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

[TestClass]
public sealed class ApiControllerTests
{
    private static ApiResponse Body(IActionResult result) =>
        (ApiResponse)((ObjectResult)result).Value!;

    // DevicesController: create

    [TestMethod]
    public void CreateLightsReturnsOkAndSubscribesTheDevice()
    {
        DeviceRegistry registry = new();
        DevicesController controller = new(registry);

        IActionResult result = controller.Create(new CreateDeviceRequest(
            "c1", new CreateLightsPayload(null, null, 1, 2, 3)));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        ApiResponse body = Body(result);
        Assert.IsTrue(body.Success);
        Assert.AreEqual("c1", body.RequestId);
        Assert.IsNotNull(body.Data);
        Assert.HasCount(1, registry.GetDevicesOfType<Lights>());
    }

    [TestMethod]
    public void CreateHelloDeviceReturnsOk()
    {
        DeviceRegistry registry = new();
        DevicesController controller = new(registry);

        IActionResult result = controller.Create(new CreateDeviceRequest(
            "c2", new CreateHelloDevicePayload("Hello")));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.HasCount(1, registry.GetDevicesOfType<HelloDevice>());
    }

    [TestMethod]
    public void CreateWithNoPayloadReturnsBadRequest()
    {
        DeviceRegistry registry = new();
        DevicesController controller = new(registry);

        IActionResult result = controller.Create(new CreateDeviceRequest("c3", null));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        Assert.IsFalse(Body(result).Success);
        Assert.IsEmpty(registry.GetDevices());
    }

    [TestMethod]
    public void CreateWithoutARequestIdGeneratesOne()
    {
        DevicesController controller = new(new DeviceRegistry());

        IActionResult result = controller.Create(new CreateDeviceRequest(null, null));

        Assert.IsTrue(Guid.TryParse(Body(result).RequestId, out _));
    }

    // DevicesController: remove

    [TestMethod]
    public void RemoveLightsReturnsOkAndUnsubscribesTheDevice()
    {
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, null, null, null), registry)!;
        DevicesController controller = new(registry);

        IActionResult result = controller.Remove(new RemoveDeviceRequest(
            "d1", new RemoveLightsPayload(lights.Guid)));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.IsEmpty(registry.GetDevices());
    }

    [TestMethod]
    public void RemoveAnUnknownGuidReturnsNotFound()
    {
        DevicesController controller = new(new DeviceRegistry());

        IActionResult result = controller.Remove(new RemoveDeviceRequest(
            "d2", new RemoveLightsPayload(Guid.NewGuid())));

        Assert.IsInstanceOfType<NotFoundObjectResult>(result);
        Assert.IsFalse(Body(result).Success);
    }

    [TestMethod]
    public void RemoveWithTheWrongDeviceTypeReturnsNotFoundAndKeepsTheDevice()
    {
        DeviceRegistry registry = new();
        HelloDevice hello = HelloDeviceManager.CreateDevice(new(), registry)!;
        DevicesController controller = new(registry);

        IActionResult result = controller.Remove(new RemoveDeviceRequest(
            "d3", new RemoveLightsPayload(hello.Guid)));

        Assert.IsInstanceOfType<NotFoundObjectResult>(result);
        Assert.HasCount(1, registry.GetDevices());
    }

    [TestMethod]
    public void RemoveWithNoPayloadReturnsBadRequest()
    {
        DevicesController controller = new(new DeviceRegistry());

        IActionResult result = controller.Remove(new RemoveDeviceRequest("d4", null));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result);
    }

    // DevicesController: get

    [TestMethod]
    public void GetWithSinceZeroReturnsTheFullSnapshot()
    {
        DeviceRegistry registry = new();
        LightsManager.CreateDevice(new CreateLightsArgs(null, null, null, null, null), registry);
        DevicesController controller = new(registry);

        IActionResult result = controller.Get(0);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        DeviceSnapshotDto snapshot = (DeviceSnapshotDto)((OkObjectResult)result).Value!;
        Assert.AreEqual(registry.Version, snapshot.Version);
        Assert.HasCount(1, snapshot.Devices);
    }

    [TestMethod]
    public void GetWithTheCurrentVersionReturnsNotModified()
    {
        DeviceRegistry registry = new();
        LightsManager.CreateDevice(new CreateLightsArgs(null, null, null, null, null), registry);
        DevicesController controller = new(registry);

        IActionResult result = controller.Get(registry.Version);

        Assert.IsInstanceOfType<StatusCodeResult>(result);
        Assert.AreEqual(304, ((StatusCodeResult)result).StatusCode);
    }

    [TestMethod]
    public void GetWithAnOlderVersionReturnsTheSnapshot()
    {
        DeviceRegistry registry = new();
        LightsManager.CreateDevice(new CreateLightsArgs(null, null, null, null, null), registry);
        DevicesController controller = new(registry);

        IActionResult result = controller.Get(registry.Version - 1);

        Assert.IsInstanceOfType<OkObjectResult>(result);
    }

    // CommandsController

    [TestMethod]
    public void RenameDeviceEndpointReturnsOkAndRenames()
    {
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, null, null, null), registry)!;
        CommandsController controller = new(new CommandDispatcher(registry));

        IActionResult result = controller.RenameDevice(new RenameDeviceRequest(
            "m1", new RenameDevicePayload(new() { { lights.Guid, "Ceiling" } })));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual("Ceiling", lights.Name);
    }

    [TestMethod]
    public void RenameDeviceEndpointWithEmptyNamesReturnsBadRequest()
    {
        CommandsController controller = new(new CommandDispatcher(new DeviceRegistry()));

        IActionResult result = controller.RenameDevice(new RenameDeviceRequest(
            "m2", new RenameDevicePayload(new())));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        Assert.IsFalse(Body(result).Success);
    }

    [TestMethod]
    public void SetLightsRgbEndpointReturnsOkAndChangesTheLights()
    {
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, 10, 20, 30), registry)!;
        CommandsController controller = new(new CommandDispatcher(registry));

        IActionResult result = controller.SetLightsRGB(new SetLightsRGBRequest(
            "m3", new SetLightsRGBPayload([lights.Guid], 5, null, null)));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual((byte)5, lights.Red);
        Assert.AreEqual((byte)20, lights.Green);
    }

    [TestMethod]
    public void SetLightsRgbEndpointWithNoGuidsReturnsBadRequest()
    {
        CommandsController controller = new(new CommandDispatcher(new DeviceRegistry()));

        IActionResult result = controller.SetLightsRGB(new SetLightsRGBRequest(
            "m4", new SetLightsRGBPayload([], 1, 2, 3)));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result);
    }

    [TestMethod]
    public void SetMessageEndpointWithEmptyMessagesReturnsBadRequest()
    {
        CommandsController controller = new(new CommandDispatcher(new DeviceRegistry()));

        IActionResult result = controller.SetMessage(new SetHelloDeviceMessageRequest(
            "m5", new SetHelloDeviceMessagePayload(new())));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result);
    }

    [TestMethod]
    public void PrintMessagesEndpointReturnsOk()
    {
        CommandsController controller = new(new CommandDispatcher(new DeviceRegistry()));

        IActionResult result = controller.PrintMessages(new PrintHelloDeviceMessageRequest("m6"));

        Assert.IsInstanceOfType<OkObjectResult>(result);
    }
}
