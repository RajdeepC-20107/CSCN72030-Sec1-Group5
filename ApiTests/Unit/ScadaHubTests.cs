using Microsoft.AspNetCore.SignalR;
using Moq;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Hubs;
using SCADAHMI_API.Hubs;
using SCADAHMI_Project;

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
        DeviceRegistry registry = new();
        registry.Subscribe(new HelloDevice());
        int expectedVersion = registry.Version;

        Mock<IDeviceClient> caller = new(); //Used in assert
        caller.Setup(c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()))
            .Returns(Task.CompletedTask);
        Mock<IDeviceClient> allClients = new(); //Used in assert
        Mock<IDeviceClient> otherClients = new(); //Used in assert
        Mock<IHubCallerClients<IDeviceClient>> clients = new();
        clients.SetupGet(c => c.Caller).Returns(caller.Object);
        clients.SetupGet(c => c.All).Returns(allClients.Object);
        clients.SetupGet(c => c.Others).Returns(otherClients.Object);

        ScadaHub hub = new(registry) { Clients = clients.Object };

        // Act
        await hub.OnConnectedAsync();

        // Assert
        caller.Verify(c => c.DevicesChanged(It.Is<DeviceSnapshotDto>(
            snapshot => snapshot.Version == expectedVersion &&
                        snapshot.Devices.Count == expectedDeviceCount)),
            Times.Once);
        allClients.Verify(
            c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()),
            Times.Never);
        otherClients.Verify(
            c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()),
            Times.Never);
    }
}
