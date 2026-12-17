using ApiTests.Support;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Hubs;
using SCADAHMI_API.Hubs;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace ApiTests.Unit;

/// <summary>
/// Test class for the DeviceStateNotifier service, which publishes
/// device snapshots to SignalR clients.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class DeviceStateNotifierTests
{
    /// <summary>
    /// Publishing a snapshot with one subscribed device should send that
    /// snapshot to all clients exactly once.
    /// </summary>
    [TestMethod]
    public async Task PublishAsync_SendsTheSnapshotToAllClients()
    {
        // Arrange
        SharedRegistry state = new();
        DeviceRegistry registry = state.Devices;
        MotionSenseableRegistry motionSenseables = state.MotionSenseables;
        registry.Subscribe(new HelloDevice());
        int version = state.Version;

        Mock<IDeviceClient> client = new();
        client.Setup(c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()))
            .Returns(Task.CompletedTask);
        Mock<IHubContext<ScadaHub, IDeviceClient>> hub = CreateHub(client);

        DeviceStateNotifier notifier = new(hub.Object, state, new TestLogger<DeviceStateNotifier>());

        // Act
        await notifier.PublishAsync(registry, motionSenseables, version);

        // Assert
        client.Verify(c => c.DevicesChanged(It.Is<DeviceSnapshotDto>(
            snapshot => snapshot.Version == version && snapshot.Devices.Count == 1 && snapshot.MotionSenseables.Count == 0)),
            Times.Once);
    }

    /// <summary>
    /// Publishing a snapshot with a throwing client should log the
    /// broadcast failure instead of throwing.
    /// </summary>
    [TestMethod]
    public async Task PublishAsync_BroadcastFailure_IsLoggedNotThrown()
    {
        // Arrange
        SharedRegistry state = new();
        DeviceRegistry registry = state.Devices;
        MotionSenseableRegistry motionSenseables = state.MotionSenseables;
        registry.Subscribe(new HelloDevice());
        InvalidOperationException expectedException = new("client is gone");

        Mock<IDeviceClient> client = new();
        client.Setup(c => c.DevicesChanged(It.IsAny<DeviceSnapshotDto>()))
            .ThrowsAsync(expectedException);
        Mock<IHubContext<ScadaHub, IDeviceClient>> hub = CreateHub(client);

        TestLogger<DeviceStateNotifier> logger = new();
        DeviceStateNotifier notifier = new(hub.Object, state, logger);

        // Act
        await notifier.PublishAsync(registry, motionSenseables, state.Version);

        // Assert
        Assert.IsTrue(logger.Entries.Any(entry =>
            entry.Level == LogLevel.Error &&
            ReferenceEquals(entry.Exception, expectedException)));
    }

    /// <summary>
    /// Creates a mocked SignalR hub to use in the test methods.
    /// </summary>
    /// <param name="client">The IDeviceClient mock</param>
    /// <returns>A mocked SignalR hub.</returns>
    private static Mock<IHubContext<ScadaHub, IDeviceClient>> CreateHub(
        Mock<IDeviceClient> client)
    {
        Mock<IHubClients<IDeviceClient>> clients = new();
        clients.SetupGet(c => c.All).Returns(client.Object);

        Mock<IHubContext<ScadaHub, IDeviceClient>> hub = new();
        hub.SetupGet(h => h.Clients).Returns(clients.Object);
        return hub;
    }
}
