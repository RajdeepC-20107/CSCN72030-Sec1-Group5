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

    /// <summary>
    /// A change handled while the show plays should raise the lights.
    /// </summary>
    [TestMethod]
    public void HandleSensedRaisesTheLightsWhileTheShowPlays()
    {
        // Arrange
        double expectedBrightness = LightsManager.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(new CreateLightsArgs(
            0, 100, null, null, null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(1))), registry)!;
        LightsManager.SetBrightness([(lights, 20)], registry);
        ShowState show = new();
        show.Start();
        EntranceDoor door = new();
        door.Opened = true;

        // Act
        bool raised = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsTrue(raised);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// A change handled while no show plays should leave the lights alone.
    /// </summary>
    [TestMethod]
    public void HandleSensedDoesNothingWhenNoShowPlays()
    {
        // Arrange
        double expectedBrightness = 20;
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(new CreateLightsArgs(
            0, 100, null, null, null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(1))), registry)!;
        LightsManager.SetBrightness([(lights, expectedBrightness)], registry);
        ShowState show = new();
        EntranceDoor door = new();
        door.Opened = true;

        // Act
        bool raised = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsFalse(raised);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// The same change seen twice, as two sensors observing one object would,
    /// should be handled once.
    /// </summary>
    [TestMethod]
    public void HandleSensedHandlesTheSameChangeOnce()
    {
        // Arrange
        DeviceRegistry registry = new();
        ShowState show = new();
        show.Start();
        EntranceDoor door = new();
        door.Opened = true;

        // Act
        bool first = MotionSensorManager.HandleSensed(door, show, registry);
        bool second = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsTrue(first);
        Assert.IsFalse(second);
    }

    /// <summary>
    /// A new change to the same object should be handled again.
    /// </summary>
    [TestMethod]
    public void HandleSensedHandlesANewChange()
    {
        // Arrange
        DeviceRegistry registry = new();
        ShowState show = new();
        show.Start();
        EntranceDoor door = new();
        door.Opened = true;
        MotionSensorManager.HandleSensed(door, show, registry);
        door.Opened = false;

        // Act
        bool handled = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsTrue(handled);
    }

    /// <summary>
    /// A change from before the show should not be handled once the show starts.
    /// </summary>
    [TestMethod]
    public void AChangeFromBeforeTheShowIsNotHandledAfterItStarts()
    {
        // Arrange
        DeviceRegistry registry = new();
        ShowState show = new();
        EntranceDoor door = new();
        door.Opened = true;
        MotionSensorManager.HandleSensed(door, show, registry);
        show.Start();

        // Act
        bool handled = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsFalse(handled);
    }
}
