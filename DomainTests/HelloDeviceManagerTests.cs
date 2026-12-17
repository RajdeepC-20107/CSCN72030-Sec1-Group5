namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for manipulating HelloDevices.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class HelloDeviceManagerTests
{
    /// <summary>
    /// Creating hello devices through the manager should subscribe both
    /// devices.
    /// </summary>
    [TestMethod]
    public void CreateDeviceSubscribesTheDevice()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        int expectedListCount = 2;

        // Act
        HelloDevice? helloDevice1 = HelloDeviceManager.CreateDevice(new(), deviceRegistry); //Used in asserts
        HelloDevice? helloDevice2 = HelloDeviceManager.CreateDevice(new(), deviceRegistry); //Used in asserts
        IReadOnlyList<HelloDevice> list = deviceRegistry.GetDevicesOfType<HelloDevice>();

        // Assert: both devices were created.
        Assert.IsNotNull(helloDevice1);
        Assert.IsNotNull(helloDevice2);

        // Assert: both created devices were subscribed.
        Assert.HasCount(expectedListCount, list);
        Assert.Contains(helloDevice1, list);
        Assert.Contains(helloDevice2, list);
    }

    /// <summary>
    /// Removing hello devices through the manager should unsubscribe them and
    /// report whether each removal happened.
    /// </summary>
    [TestMethod]
    public void RemoveDeviceUnsubscribesAndReportsWhetherItRemoved()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        HelloDevice helloDevice1 = HelloDeviceManager.CreateDevice(new(), deviceRegistry)!;
        HelloDevice helloDevice2 = HelloDeviceManager.CreateDevice(new(), deviceRegistry)!;
        bool expectedFirstRemove = true;
        bool expectedSecondRemove = true;
        bool expectedDuplicateRemove = false;

        // Act
        bool firstRemove = HelloDeviceManager.RemoveDevice(helloDevice1, deviceRegistry);
        bool secondRemove = HelloDeviceManager.RemoveDevice(helloDevice2, deviceRegistry);
        bool duplicateRemove = HelloDeviceManager.RemoveDevice(helloDevice1, deviceRegistry);
        IReadOnlyList<HelloDevice> remaining = deviceRegistry.GetDevicesOfType<HelloDevice>();

        // Assert
        Assert.AreEqual(expectedFirstRemove, firstRemove);
        Assert.AreEqual(expectedSecondRemove, secondRemove);
        Assert.AreEqual(expectedDuplicateRemove, duplicateRemove);
        Assert.IsEmpty(remaining);
    }

    /// <summary>
    /// Setting hello device messages for a subset of devices should change only
    /// the listed devices.
    /// </summary>
    [TestMethod]
    public void SetHelloDeviceMessagesChangesOnlyListedDevices()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        HelloDevice helloDevice1 = HelloDeviceManager.CreateDevice(new(), deviceRegistry)!;
        HelloDevice helloDevice2 = HelloDeviceManager.CreateDevice(new(), deviceRegistry)!;
        HelloDevice helloDevice3 = HelloDeviceManager.CreateDevice(new(), deviceRegistry)!;
        string expectedMessage1 = "New Message!";
        string expectedUnchangedMessage = helloDevice2.Message;
        string expectedMessage3 = "New Message...";

        // Act
        HelloDeviceManager.SetHelloDeviceMessages(
            [
                (helloDevice1, expectedMessage1),
                (helloDevice3, expectedMessage3)
            ],
            deviceRegistry
        );

        // Assert
        Assert.AreEqual(expectedMessage1, helloDevice1.Message);
        Assert.AreEqual(expectedUnchangedMessage, helloDevice2.Message);
        Assert.AreEqual(expectedMessage3, helloDevice3.Message);
    }
}
