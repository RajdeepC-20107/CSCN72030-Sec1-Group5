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
        LightsManager.FollowShow(show, registry);
        show.Start();
        EntranceDoor door = new();
        door.Opened = true;

        // Act
        bool raised = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsTrue(raised);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        LightsManager.ResetDoorBrightenStateForTests(registry);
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
    /// <summary>
    /// A seat occupancy change should rebalance speakers to occupied seats.
    /// </summary>
    [TestMethod]
    public void HandleSensedSeatChangeRebalancesSpeakers()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        StereoSpeaker left = StereoSpeakerManager.CreateDevice(new CreateStereoSpeakerArgs(
            new(0, 0, 0), new(0, 0, 0), 100, null), registry)!;
        StereoSpeaker right = StereoSpeakerManager.CreateDevice(new CreateStereoSpeakerArgs(
            new(10, 0, 0), new(0, 0, 0), 100, null), registry)!;
        StereoSpeakerManager.SetVolume([(left, 50), (right, 50)], registry);
        Seat seat = new(new Position3D(8, 0, 0));
        senseables.Subscribe(seat);
        seat.SeatedOn = true;

        // Act
        bool handled = MotionSensorManager.HandleSensed(seat, new ShowState(), registry, senseables);

        // Assert
        Assert.IsTrue(handled);
        Assert.AreEqual(80.0, left.Volume, 0.001);
        Assert.AreEqual(20.0, right.Volume, 0.001);
        Assert.AreEqual(new Position3D(8, 0, 0), left.FocusPosition);
    }

    /// <summary>
    /// The same seat change should not rebalance speakers twice.
    /// </summary>
    [TestMethod]
    public void HandleSensedSeatChangeDedupesSameChange()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        StereoSpeaker left = StereoSpeakerManager.CreateDevice(new CreateStereoSpeakerArgs(
            new(0, 0, 0), new(0, 0, 0), 100, null), registry)!;
        StereoSpeaker right = StereoSpeakerManager.CreateDevice(new CreateStereoSpeakerArgs(
            new(10, 0, 0), new(0, 0, 0), 100, null), registry)!;
        StereoSpeakerManager.SetVolume([(left, 50), (right, 50)], registry);
        Seat seat = new(new Position3D(8, 0, 0));
        senseables.Subscribe(seat);
        seat.SeatedOn = true;
        MotionSensorManager.HandleSensed(seat, new ShowState(), registry, senseables);
        StereoSpeakerManager.SetVolume([(left, 10), (right, 10)], registry);

        // Act
        bool handled = MotionSensorManager.HandleSensed(seat, new ShowState(), registry, senseables);

        // Assert
        Assert.IsFalse(handled);
        Assert.AreEqual(10.0, left.Volume, 0.001);
        Assert.AreEqual(10.0, right.Volume, 0.001);
    }

    /// <summary>
    /// A door opening while the show plays should brighten lights temporarily.
    /// </summary>
    [TestMethod]
    public async Task HandleSensedOpenDoorBrightensTemporarilyDuringShow()
    {
        // Arrange
        LightsManager.ResetDoorBrightenStateForTests();
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(new CreateLightsArgs(
            0, 100, null, null, null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(1))), registry)!;
        LightsManager.SetBrightness([(lights, 40)], registry);
        ShowState show = new();
        LightsManager.FollowShow(show, registry);
        show.Start();
        EntranceDoor door = new();
        door.Opened = true;

        // Act
        bool handled = MotionSensorManager.HandleSensed(door, show, registry, new MotionSenseableRegistry());

        // Assert
        Assert.IsTrue(handled);
        Assert.AreEqual(LightsManager.MOTION_LEVEL, lights.TargetBrightness);
        await Task.Delay(60);
        Assert.AreEqual(LightsManager.MOTION_LEVEL, lights.TargetBrightness);
        LightsManager.ResetDoorBrightenStateForTests();
    }

    /// <summary>
    /// A closed door should not trigger the door-brighten behavior.
    /// </summary>
    [TestMethod]
    public void HandleSensedClosedDoorDoesNothing()
    {
        // Arrange
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(new CreateLightsArgs(
            0, 100, null, null, null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(1))), registry)!;
        LightsManager.SetBrightness([(lights, 20)], registry);
        ShowState show = new();
        show.Start();
        EntranceDoor door = new() { Opened = false };
        door.Opened = false; // no change, but ensure closed

        // Act
        bool handled = MotionSensorManager.HandleSensed(door, show, registry, new MotionSenseableRegistry());

        // Assert
        Assert.IsFalse(handled);
        Assert.AreEqual(20, lights.TargetBrightness);
    }

    [TestMethod]
    public void HandleSensedHandlesTheSameChangeOnce()
    {
        // Arrange
        DeviceRegistry registry = new();
        LightsManager.CreateDevice(new CreateLightsArgs(
            0, 100, null, null, null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(1))), registry);
        ShowState show = new();
        LightsManager.FollowShow(show, registry);
        show.Start();
        EntranceDoor door = new();
        door.Opened = true;

        // Act
        bool first = MotionSensorManager.HandleSensed(door, show, registry);
        bool second = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsTrue(first);
        Assert.IsFalse(second);
        LightsManager.ResetDoorBrightenStateForTests(registry);
    }

    /// <summary>
    /// A new change to the same object should be handled again.
    /// </summary>
    [TestMethod]
    public void HandleSensedHandlesANewChange()
    {
        // Arrange
        DeviceRegistry registry = new();
        LightsManager.CreateDevice(new CreateLightsArgs(
            0, 100, null, null, null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(1))), registry);
        ShowState show = new();
        LightsManager.FollowShow(show, registry);
        show.Start();
        EntranceDoor door = new();
        door.Opened = true;
        MotionSensorManager.HandleSensed(door, show, registry);
        door.Opened = false;
        MotionSensorManager.HandleSensed(door, show, registry); // closed change (deduped from brighten action)
        door.Opened = true; // new open change

        // Act
        bool handled = MotionSensorManager.HandleSensed(door, show, registry);

        // Assert
        Assert.IsTrue(handled);
        LightsManager.ResetDoorBrightenStateForTests(registry);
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
