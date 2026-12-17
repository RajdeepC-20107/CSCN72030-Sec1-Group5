namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the
/// command bus.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class CommandBusTests
{
    /// <summary>
    /// Publishing a set-message command where the devices are subscribed
    /// should change every listed device.
    /// </summary>
    [TestMethod]
    public void PublishingSetMessageChangesEveryListedDevice()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        HelloDevice helloDevice1 = new();
        HelloDevice helloDevice2 = new();
        deviceRegistry.Subscribe(helloDevice1);
        deviceRegistry.Subscribe(helloDevice2);
        string expectedMessage = "A new message!";

        // Act
        CommandBus bus = new();
        bus.PublishCommand(
            new SetHelloDeviceCommand(),
            new SetHelloDeviceCommandArgs(
                [(helloDevice1, expectedMessage),
                (helloDevice2, expectedMessage)]
            ),
            deviceRegistry
        );

        // Assert
        Assert.AreEqual(expectedMessage, helloDevice1.Message);
        Assert.AreEqual(expectedMessage, helloDevice2.Message);
    }

    /// <summary>
    /// Publishing a command with subscribed devices should raise the
    /// command-executed event and bump the version.
    /// </summary>
    [TestMethod]
    public void RaisesCommandExecutedEventAndBumpsVersion()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        HelloDevice helloDevice = new();
        deviceRegistry.Subscribe(helloDevice);
        CommandExecutedEventArgs? captured = null;
        int versionBefore = deviceRegistry.Version;
        int expectedVersion = versionBefore + 1;
        CommandBus bus = new();

        /// <summary>
        /// Captures the command-executed event raised for this registry.
        /// </summary>
        void Handler(object? sender, CommandExecutedEventArgs e)
        {
            if (ReferenceEquals(e.Registry, deviceRegistry))
            {
                captured = e;
            }
        }

        bus.CommandExecuted += Handler;

        // Act
        try
        {
            bus.PublishCommand(
                new SetHelloDeviceCommand(),
                new SetHelloDeviceCommandArgs(
                    [(helloDevice, "Event!")]
                ),
                deviceRegistry);
        }
        finally
        {
            bus.CommandExecuted -= Handler;
        }

        // Assert
        Assert.IsNotNull(captured);
        Assert.AreEqual(expectedVersion, captured.Version);
        Assert.AreEqual(deviceRegistry.Version, captured.Version);
    }
}
