using ApiTests.Support;
using SCADAHMI_API.Services;
using SCADAHMI_Project;

namespace ApiTests.Unit;

/// <summary>
/// Test class for Services/CommandLogSubscription, which forwards
/// CommandBus events into the event log queue for the lifetime of 
/// a host.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class CommandLogSubscriptionTests
{
    /// <summary>
    /// Publishing a command with a live CommandLogSubscription should 
    /// queue a CommandEvent for logging.
    /// </summary>
    [TestMethod]
    public void Subscribe_LogsPublishedCommands()
    {
        // Arrange
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());
        CommandBus bus = new();
        DeviceRegistry registry = new();
        HelloDevice device = new();
        registry.Subscribe(device);
        using CommandLogSubscription subscription = new(bus, service);

        // Act
        bus.PublishCommand(
            new SetHelloDeviceCommand(),
            new SetHelloDeviceCommandArgs([(device, "first")]),
            registry);

        // Assert
        Assert.IsTrue(queue.TryRead(out EventLogEntry? entry));
        Assert.IsNotNull(entry!.CommandEvent);
    }

    /// <summary>
    /// Publishing a command with a disposed CommandLogSubscription should 
    /// leave the event log queue empty.
    /// </summary>
    [TestMethod]
    public void Dispose_StopsLoggingPublishedCommands()
    {
        // Arrange
        EventLogQueue queue = new();
        EventLogService service = new(queue, new TestLogger<EventLogService>());
        CommandBus bus = new();
        DeviceRegistry registry = new();
        HelloDevice device = new();
        registry.Subscribe(device);
        CommandLogSubscription subscription = new(bus, service);
        subscription.Dispose();

        // Act
        bus.PublishCommand(
            new SetHelloDeviceCommand(),
            new SetHelloDeviceCommandArgs([(device, "second")]),
            registry);

        // Assert
        Assert.IsFalse(queue.TryRead(out _));
    }
}
