using Microsoft.AspNetCore.SignalR;
using Moq;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Hubs;
using SCADAHMI_API.Hubs;
using SCADAHMI_Project;
using SCADAHMI_API.Services;

namespace ApiTests.Unit;

/// <summary>
/// Test class for ScadaHub, the SignalR hub that sends the current device
/// snapshot to a client when it connects.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class ScadaHubTests
{
    /// <summary>
    /// Connecting where the registry has one device should send the current
    /// snapshot to the calling client only, exactly once.
    /// </summary>
    [TestMethod]
    public async Task OnConnectedAsync_SendsTheSnapshotToTheCallerOnly()
    {
        // Arrange
        int expectedDeviceCount = 1;
        SharedRegistry state = new();
        DeviceRegistry registry = state.Devices;
        MotionSenseableRegistry motionSenseables = state.MotionSenseables;
        registry.Subscribe(new HelloDevice());

        Mock<IDeviceClient> caller = new(); //Used in assert
        caller.Setup(c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()))
            .Returns(Task.CompletedTask);
        Mock<IDeviceClient> allClients = new(); //Used in assert
        Mock<IDeviceClient> otherClients = new(); //Used in assert
        Mock<IHubCallerClients<IDeviceClient>> clients = new();
        clients.SetupGet(c => c.Caller).Returns(caller.Object);
        clients.SetupGet(c => c.All).Returns(allClients.Object);
        clients.SetupGet(c => c.Others).Returns(otherClients.Object);

        Mock<Microsoft.Extensions.Logging.ILogger<SCADAHMI_API.Services.DeviceStateNotifier>> logger = new();
        Mock<IHubContext<ScadaHub, IDeviceClient>> hubContext = new();
        Mock<IHubClients<IDeviceClient>> hubClients = new();
        hubClients.SetupGet(c => c.All).Returns(Mock.Of<IDeviceClient>());
        hubContext.SetupGet(h => h.Clients).Returns(hubClients.Object);
        DeviceStateNotifier notifier = new(hubContext.Object, state, logger.Object);
        Mock<Microsoft.Extensions.Logging.ILogger<InterruptNotifier>> interruptLogger = new();
        InterruptNotifier interrupts = new(hubContext.Object, new InterruptHandler(), registry, interruptLogger.Object);
        ScadaHub hub = new(registry, motionSenseables, notifier, interrupts) { Clients = clients.Object };

        // Act
        await hub.OnConnectedAsync();

        // Assert
        caller.Verify(c => c.DevicesChanged(It.Is<DeviceSnapshotDto>(
            snapshot => snapshot.Devices.Count == expectedDeviceCount &&
                        snapshot.MotionSenseables.Count == 0)),
            Times.Once);
        allClients.Verify(
            c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()),
            Times.Never);
        otherClients.Verify(
            c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()),
            Times.Never);
    }
}
