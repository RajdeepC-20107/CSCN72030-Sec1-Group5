namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the motion sensor manager.
/// </summary>
[TestClass]
public sealed class MotionSensorManagerTests
{
    /// <summary>
    /// Creating a sensor should subscribe the sensor and its seats.
    /// </summary>
    [TestMethod]
    public void CreateSubscribesTheSensorAndItsSeats()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        int expectedSeatCount = 5;
        CreateMotionSensorArgs args = new(DataFileTestHelper.NewPath(), expectedSeatCount);

        // Act
        MotionSensor? sensor = MotionSensorManager.CreateDevice(args, registry, senseables);

        // Assert
        Assert.IsNotNull(sensor);
        Assert.HasCount(expectedSeatCount, sensor.Seats);
        Assert.HasCount(expectedSeatCount, senseables.GetAllOfType<Seat>());
        Assert.AreSame(sensor, registry.GetDeviceOfType<MotionSensor>(sensor.Guid));
    }

    /// <summary>
    /// Removing a sensor should unsubscribe the sensor and its seats.
    /// </summary>
    [TestMethod]
    public void RemoveUnsubscribesTheSensorAndItsSeats()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        MotionSensor sensor = MotionSensorManager.CreateDevice(
            new CreateMotionSensorArgs(DataFileTestHelper.NewPath()), registry, senseables)!;

        // Act
        bool removed = MotionSensorManager.RemoveDevice(sensor, registry, senseables);
        bool removedAgain = MotionSensorManager.RemoveDevice(sensor, registry, senseables);

        // Assert
        Assert.IsTrue(removed);
        Assert.IsFalse(removedAgain);
        Assert.IsEmpty(registry.GetDevicesOfType<MotionSensor>());
        Assert.IsEmpty(senseables.GetAll());
    }

    /// <summary>
    /// Two sensors should keep their own seats in the registry.
    /// </summary>
    [TestMethod]
    public void TwoSensorsKeepTheirOwnSeats()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        int seatsPerSensor = 3;
        int expectedTotal = seatsPerSensor * 2;
        int expectedAfterRemoving = seatsPerSensor;
        MotionSensor first = MotionSensorManager.CreateDevice(
            new CreateMotionSensorArgs(DataFileTestHelper.NewPath(), seatsPerSensor), registry, senseables)!;
        MotionSensor second = MotionSensorManager.CreateDevice(
            new CreateMotionSensorArgs(DataFileTestHelper.NewPath(), seatsPerSensor), registry, senseables)!;
        int totalBefore = senseables.GetAll().Count;

        // Act
        MotionSensorManager.RemoveDevice(first, registry, senseables);
        IReadOnlyList<Seat> remaining = senseables.GetAllOfType<Seat>();

        // Assert
        Assert.AreEqual(expectedTotal, totalBefore);
        Assert.HasCount(expectedAfterRemoving, remaining);
        CollectionAssert.AreEquivalent(second.Seats.ToList(), remaining.ToList());
    }

    /// <summary>
    /// Removing a sensor by GUID should still work for a sensor in the registry.
    /// </summary>
    [TestMethod]
    public void RemoveByGuidRemovesTheSensor()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        MotionSensor sensor = MotionSensorManager.CreateDevice(
            new CreateMotionSensorArgs(DataFileTestHelper.NewPath()), registry, senseables)!;

        // Act
        bool removed = MotionSensorManager.RemoveDevice(sensor.Guid, registry);
        IReadOnlyList<MotionSensor> remaining = registry.GetDevicesOfType<MotionSensor>();

        // Assert
        Assert.IsTrue(removed);
        Assert.IsEmpty(remaining);
    }
}
