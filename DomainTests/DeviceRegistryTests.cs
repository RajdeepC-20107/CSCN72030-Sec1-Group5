namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the
/// device registry.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class DeviceRegistryTests
{
    /// <summary>
    /// Subscribing hello devices with a duplicate should keep each device only
    /// once.
    /// </summary>
    [TestMethod]
    public void SubscribeHelloDevices()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        HelloDevice helloDevice1 = new(); //Used in assert
        HelloDevice helloDevice2 = new(); //Used in assert
        int expectedListCount = 2;

        // Act
        deviceRegistry.Subscribe(helloDevice1);
        deviceRegistry.Subscribe(helloDevice2);
        deviceRegistry.Subscribe(helloDevice1);
        IReadOnlyList<HelloDevice> list = deviceRegistry.GetDevicesOfType<HelloDevice>();

        // Assert
        Assert.HasCount(expectedListCount, list);
        Assert.Contains(helloDevice1, list);
        Assert.Contains(helloDevice2, list);
    }

    /// <summary>
    /// Unsubscribing hello devices including duplicates should remove them all.
    /// </summary>
    [TestMethod]
    public void UnsubscribeHelloDevices()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        HelloDevice helloDevice1 = new();
        HelloDevice helloDevice2 = new();
        deviceRegistry.Subscribe(helloDevice1);
        deviceRegistry.Subscribe(helloDevice2);

        // Act
        deviceRegistry.Unsubscribe(helloDevice1);
        deviceRegistry.Unsubscribe(helloDevice2);
        deviceRegistry.Unsubscribe(helloDevice1);
        IReadOnlyList<HelloDevice> list = deviceRegistry.GetDevicesOfType<HelloDevice>();

        // Assert
        Assert.IsEmpty(list);
    }

    /// <summary>
    /// Subscribing and unsubscribing with duplicate calls should bump the
    /// version only when the set changes.
    /// </summary>
    [TestMethod]
    public void VersionChangesOnSubscribeAndUnsubscribe()
    {
        // Arrange
        DeviceRegistry deviceRegistry = new();
        HelloDevice helloDevice = new();
        int versionBefore = deviceRegistry.Version;
        int expectedVersionAfterSubscribe = versionBefore + 1;
        int expectedVersionAfterUnsubscribe = versionBefore + 2;

        // Act
        bool firstSubscribe = deviceRegistry.Subscribe(helloDevice);
        int versionAfterFirstSubscribe = deviceRegistry.Version;
        bool duplicateSubscribe = deviceRegistry.Subscribe(helloDevice);
        int versionAfterDuplicateSubscribe = deviceRegistry.Version;
        bool unsubscribe = deviceRegistry.Unsubscribe(helloDevice);
        int versionAfterUnsubscribe = deviceRegistry.Version;
        bool duplicateUnsubscribe = deviceRegistry.Unsubscribe(helloDevice);
        int versionAfterDuplicateUnsubscribe = deviceRegistry.Version;

        // Assert: the first subscribe succeeds and a duplicate does not change the version.
        Assert.IsTrue(firstSubscribe);
        Assert.AreEqual(expectedVersionAfterSubscribe, versionAfterFirstSubscribe);
        Assert.IsFalse(duplicateSubscribe);
        Assert.AreEqual(expectedVersionAfterSubscribe, versionAfterDuplicateSubscribe);

        // Assert: the first unsubscribe succeeds and a duplicate does not change the version.
        Assert.IsTrue(unsubscribe);
        Assert.AreEqual(expectedVersionAfterUnsubscribe, versionAfterUnsubscribe);
        Assert.IsFalse(duplicateUnsubscribe);
        Assert.AreEqual(expectedVersionAfterUnsubscribe, versionAfterDuplicateUnsubscribe);
    }
}
