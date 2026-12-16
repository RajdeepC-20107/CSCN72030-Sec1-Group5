namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for the lights manager: setting a level, and the lights that
/// follow the show (dim at the start, rise on motion, come back at the end).
/// </summary>
[TestClass]
public sealed class LightsManagerTests
{
    /// <summary>
    /// Creates lights subscribed to the registry with a three-line data file.
    /// </summary>
    private static Lights NewLights(DeviceRegistry registry, ushort? minimum = 0) =>
        LightsManager.CreateDevice(
            new CreateLightsArgs(minimum, 100, null, null, null,
                DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;

    /// <summary>
    /// A seat sensor that reports the given occupancy masks one poll at a time.
    /// It observes one registry seat per bit used by the masks.
    /// </summary>
    private static MotionSensor NewSensor(DeviceRegistry registry, ShowState show, params int[] masks)
    {
        MotionSenseableRegistry senseables = new();
        MotionSensor sensor = MotionSensorManager.CreateDevice(
            new CreateMotionSensorArgs(DataFileTestHelper.WriteFile(
                masks.Select((mask, i) => $"2026-11-16T19:00:{i:00},{mask},seats,Ok").ToArray())),
            registry,
            senseables,
            show)!;

        int seatCount = Math.Max(1, (int)Math.Ceiling(Math.Log2(masks.DefaultIfEmpty(0).Max() + 1)));
        seatCount = Math.Max(seatCount, 4);
        for (int i = 0; i < seatCount; i++)
        {
            Seat seat = SeatManager.CreateSeat(new CreateSeatArgs(new Position3D(i, 0, 0)), senseables)!;
            sensor.Observe(seat);
        }
        return sensor;
    }

    /// <summary>
    /// A show that the lights in the registry follow.
    /// </summary>
    private static ShowState NewShow(DeviceRegistry registry)
    {
        ShowState show = new();
        LightsManager.FollowShow(show, registry);
        return show;
    }

    // Dimming when the show starts

    /// <summary>
    /// Starting a show while the lights are at sixty should dim them to the
    /// dim level.
    /// </summary>
    [TestMethod]
    public void LightsAtSixtyDimToTheDimLevelWhenTheShowStarts()
    {
        // Arrange
        double initialBrightness = 60;
        double expectedBrightness = LightsManager.DIM_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);

        // Act
        show.Start();

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.IsTrue(lights.IsDimmed);
        Assert.IsTrue(show.Playing);
    }

    /// <summary>
    /// Starting a show with registered lights should bump the registry
    /// version.
    /// </summary>
    [TestMethod]
    public void StartingTheShowBumpsTheRegistryVersion()
    {
        // Arrange
        DeviceRegistry registry = new();
        NewLights(registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;
        ShowState show = NewShow(registry);

        // Act
        show.Start();

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Starting a show while the lights are already below the dim level should
    /// leave them where they are.
    /// </summary>
    [TestMethod]
    public void LightsAlreadyDimmerThanTheDimLevelStayWhereTheyAre()
    {
        // Arrange
        double initialBrightness = 8;
        double expectedBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);

        // Act
        show.Start();

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Starting a show with multiple lights should dim every light.
    /// </summary>
    [TestMethod]
    public void EveryLightDimsWhenTheShowStarts()
    {
        // Arrange
        double expectedBrightness = LightsManager.DIM_LEVEL;
        DeviceRegistry registry = new();
        Lights first = NewLights(registry);
        Lights second = NewLights(registry);
        ShowState show = NewShow(registry);

        // Act
        show.Start();

        // Assert
        Assert.AreEqual(expectedBrightness, first.TargetBrightness);
        Assert.AreEqual(expectedBrightness, second.TargetBrightness);
    }

    /// <summary>
    /// Starting a show that is already playing should not dim the lights again.
    /// </summary>
    [TestMethod]
    public void StartingAShowThatIsAlreadyPlayingDoesNothing()
    {
        // Arrange
        double handSetBrightness = 40;
        double expectedBrightness = handSetBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        show.Start();
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        bool started = show.Start();

        // Assert
        Assert.IsFalse(started);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Starting a show with no lights registered should still mark the show as
    /// playing.
    /// </summary>
    [TestMethod]
    public void TheShowCanStartWithNoLightsRegistered()
    {
        // Arrange
        ShowState show = NewShow(new DeviceRegistry());

        // Act
        bool started = show.Start();

        // Assert
        Assert.IsTrue(started);
        Assert.IsTrue(show.Playing);
    }

    /// <summary>
    /// An entrance door opening during a show should brighten lights and dim them after the timer.
    /// </summary>
    [TestMethod]
    public async Task DoorOpenDuringShowBrightensThenDimsAfterTimer()
    {
        DeviceRegistry registry = new();
        LightsManager.ResetDoorBrightenStateForTests(registry);
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 40)], registry);
        ShowState show = NewShow(registry);
        show.Start();

        bool brightened = LightsManager.BrightenForDoor(show, registry, TimeSpan.FromMilliseconds(30));

        Assert.IsTrue(brightened);
        Assert.AreEqual(LightsManager.MOTION_LEVEL, lights.TargetBrightness);
        await Task.Delay(80);
        Assert.AreEqual(LightsManager.DIM_LEVEL, lights.TargetBrightness);
        Assert.AreEqual(40, lights.LevelBeforeShow);
        LightsManager.ResetDoorBrightenStateForTests(registry);
    }

    /// <summary>
    /// A door opening again before the timer ends should reset the timer.
    /// </summary>
    [TestMethod]
    public async Task DoorOpenAgainResetsBrightenTimer()
    {
        DeviceRegistry registry = new();
        LightsManager.ResetDoorBrightenStateForTests(registry);
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 40)], registry);
        ShowState show = NewShow(registry);
        show.Start();

        LightsManager.BrightenForDoor(show, registry, TimeSpan.FromMilliseconds(80));
        await Task.Delay(40);
        LightsManager.BrightenForDoor(show, registry, TimeSpan.FromMilliseconds(80));
        await Task.Delay(50);

        Assert.AreEqual(LightsManager.MOTION_LEVEL, lights.TargetBrightness); // original timer would have elapsed
        await Task.Delay(50);
        Assert.AreEqual(LightsManager.DIM_LEVEL, lights.TargetBrightness);
        LightsManager.ResetDoorBrightenStateForTests(registry);
    }

    /// <summary>
    /// If the show ends while door-brightened, lights stay bright until timer ends, then restore.
    /// </summary>
    [TestMethod]
    public async Task ShowEndDuringDoorBrightenKeepsLightsBrightUntilTimerEnds()
    {
        DeviceRegistry registry = new();
        LightsManager.ResetDoorBrightenStateForTests(registry);
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 40)], registry);
        ShowState show = NewShow(registry);
        show.Start();
        LightsManager.BrightenForDoor(show, registry, TimeSpan.FromMilliseconds(80));

        show.End();

        Assert.AreEqual(LightsManager.MOTION_LEVEL, lights.TargetBrightness);
        Assert.IsFalse(show.Playing);
        await Task.Delay(120);
        Assert.AreEqual(40, lights.TargetBrightness);
        Assert.IsNull(lights.LevelBeforeShow);
        LightsManager.ResetDoorBrightenStateForTests(registry);
    }

    /// <summary>
    /// Door open should not brighten when no show is playing.
    /// </summary>
    [TestMethod]
    public void DoorOpenWhenShowNotPlayingDoesNothing()
    {
        DeviceRegistry registry = new();
        LightsManager.ResetDoorBrightenStateForTests(registry);
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 40)], registry);
        ShowState show = NewShow(registry);

        bool brightened = LightsManager.BrightenForDoor(show, registry, TimeSpan.FromMilliseconds(30));

        Assert.IsFalse(brightened);
        Assert.AreEqual(40, lights.TargetBrightness);
        LightsManager.ResetDoorBrightenStateForTests(registry);
    }

    /// <summary>
    /// Manual brightness change during door-brighten hold should not be overridden by timer.
    /// </summary>
    [TestMethod]
    public async Task ManualChangeDuringDoorBrightenIsNotOverridden()
    {
        DeviceRegistry registry = new();
        LightsManager.ResetDoorBrightenStateForTests(registry);
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 40)], registry);
        ShowState show = NewShow(registry);
        show.Start();
        LightsManager.BrightenForDoor(show, registry, TimeSpan.FromMilliseconds(30));
        LightsManager.SetBrightness([(lights, 70)], registry); // manual/operator change

        await Task.Delay(80);

        Assert.AreEqual(70, lights.TargetBrightness);
        LightsManager.ResetDoorBrightenStateForTests(registry);
    }

    // Rising on motion

    /// <summary>
    /// A seat that changes during the show should raise the lights to the
    /// motion level.
    /// </summary>
    [TestMethod]
    public void MovementDuringTheShowRaisesTheLights()
    {
        // Arrange
        double expectedBrightness = LightsManager.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 0, 1, 1);
        show.Start();
        DevicePoller.PollOnce(registry); // Nobody sits yet.

        // Act
        DevicePoller.PollOnce(registry); // Someone sits.

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Polling a seat sensor with no change during the show should leave the
    /// lights dimmed.
    /// </summary>
    [TestMethod]
    public void NoMovementLeavesTheLightsDimmed()
    {
        // Arrange
        double expectedBrightness = LightsManager.DIM_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 3, 3, 3);
        DevicePoller.PollOnce(registry); // The seats fill before the show.
        show.Start();

        // Act
        DevicePoller.PollOnce(registry);
        DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Movement before the show starts should not change the lights.
    /// </summary>
    [TestMethod]
    public void MovementBeforeTheShowDoesNotChangeTheLights()
    {
        // Arrange
        double initialBrightness = 30;
        double expectedBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 0, 1, 3);

        // Act
        DevicePoller.PollOnce(registry);
        DevicePoller.PollOnce(registry);
        DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Movement from before the show should not count as movement during it.
    /// </summary>
    [TestMethod]
    public void MovementFromBeforeTheShowDoesNotCountAsMovementDuringIt()
    {
        // Arrange
        double expectedDimLevel = LightsManager.DIM_LEVEL;
        double expectedMotionLevel = LightsManager.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 0, 1, 1, 3);
        DevicePoller.PollOnce(registry);
        DevicePoller.PollOnce(registry);
        show.Start();

        // Act
        DevicePoller.PollOnce(registry);
        double brightnessAfterStart = lights.TargetBrightness;
        DevicePoller.PollOnce(registry);
        double brightnessAfterMovement = lights.TargetBrightness;

        // Assert
        Assert.AreEqual(expectedDimLevel, brightnessAfterStart);
        Assert.AreEqual(expectedMotionLevel, brightnessAfterMovement);
    }

    /// <summary>
    /// Movement after the show ends should not change the lights.
    /// </summary>
    [TestMethod]
    public void MovementAfterTheShowEndsDoesNotChangeTheLights()
    {
        // Arrange
        double expectedBrightness = 100;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 0, 1);
        show.Start();
        DevicePoller.PollOnce(registry);
        show.End();

        // Act
        DevicePoller.PollOnce(registry);

        // Assert
        Assert.IsFalse(show.Playing);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Movement while the lights are already brighter than the motion level
    /// should not lower them.
    /// </summary>
    [TestMethod]
    public void LightsAlreadyBrighterThanTheMotionLevelAreNotLowered()
    {
        // Arrange
        double handSetBrightness = 85;
        double expectedBrightness = handSetBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 0, 1);
        show.Start();
        DevicePoller.PollOnce(registry);
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// The entrance door opening during the show should raise the lights the
    /// same way a seat does.
    /// </summary>
    [TestMethod]
    public void TheDoorOpeningDuringTheShowRaisesTheLights()
    {
        // Arrange
        double expectedBrightness = LightsManager.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        MotionSensor sensor = NewSensor(registry, show, 0);
        EntranceDoor door = new();
        sensor.Observe(door);
        show.Start();

        // Act
        door.Opened = true;

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// The entrance door opening before the show should not change the lights.
    /// </summary>
    [TestMethod]
    public void TheDoorOpeningBeforeTheShowDoesNotChangeTheLights()
    {
        // Arrange
        double expectedBrightness = 100;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        MotionSensor sensor = NewSensor(registry, show, 0);
        EntranceDoor door = new();
        sensor.Observe(door);

        // Act
        door.Opened = true;

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    // A level set by hand

    /// <summary>
    /// Setting a level by hand during a show should hold it until the next
    /// motion event.
    /// </summary>
    [TestMethod]
    public void AHandSetLevelHoldsUntilTheNextEvent()
    {
        // Arrange
        double handSetBrightness = 40;
        double expectedMotionLevel = LightsManager.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 0, 0, 0, 1);
        show.Start();
        DevicePoller.PollOnce(registry);
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        DevicePoller.PollOnce(registry);
        DevicePoller.PollOnce(registry);
        double brightnessAfterNoMovement = lights.TargetBrightness;
        DevicePoller.PollOnce(registry);
        double brightnessAfterMovement = lights.TargetBrightness;

        // Assert
        Assert.AreEqual(handSetBrightness, brightnessAfterNoMovement);
        Assert.AreEqual(expectedMotionLevel, brightnessAfterMovement);
    }

    // Ending the show

    /// <summary>
    /// Ending a show should restore the brightness from before the show.
    /// </summary>
    [TestMethod]
    public void EndingTheShowBringsTheLightsBackToTheirLevelFromBeforeIt()
    {
        // Arrange
        double initialBrightness = 60;
        double expectedDimLevel = LightsManager.DIM_LEVEL;
        double expectedRestoredBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);
        show.Start();
        double brightnessDuringShow = lights.TargetBrightness;

        // Act
        show.End();

        // Assert
        Assert.AreEqual(expectedDimLevel, brightnessDuringShow);
        Assert.AreEqual(expectedRestoredBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Ending a show after the lights rose on movement should restore the
    /// brightness from before the show.
    /// </summary>
    [TestMethod]
    public void EndingTheShowAfterTheLightsRoseOnMovementRestoresTheLevelFromBeforeIt()
    {
        // Arrange
        double initialBrightness = 30;
        double expectedMotionLevel = LightsManager.MOTION_LEVEL;
        double expectedRestoredBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);
        NewSensor(registry, show, 0, 1);
        show.Start();
        DevicePoller.PollOnce(registry);
        DevicePoller.PollOnce(registry);
        double brightnessDuringShow = lights.TargetBrightness;

        // Act
        show.End();

        // Assert
        Assert.AreEqual(expectedMotionLevel, brightnessDuringShow);
        Assert.AreEqual(expectedRestoredBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Ending a show after a level was set by hand should leave that level
    /// alone.
    /// </summary>
    [TestMethod]
    public void EndingTheShowLeavesALevelSetByHandDuringItAlone()
    {
        // Arrange
        double initialBrightness = 60;
        double handSetBrightness = 40;
        double expectedBrightness = handSetBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);
        show.Start();
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        show.End();

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Ending a show where the lights were already below the dim level should
    /// leave them unchanged and keep the version.
    /// </summary>
    [TestMethod]
    public void EndingTheShowKeepsALevelThatWasAlreadyDimmerThanTheDimLevel()
    {
        // Arrange
        double initialBrightness = 8;
        double expectedBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);
        show.Start();
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        show.End();

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Ending a show that restores the lights should bump the registry version.
    /// </summary>
    [TestMethod]
    public void EndingTheShowBumpsTheVersionWhenLightsAreRestored()
    {
        // Arrange
        DeviceRegistry registry = new();
        NewLights(registry);
        ShowState show = NewShow(registry);
        show.Start();
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;

        // Act
        show.End();

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Ending the same show twice should restore only once.
    /// </summary>
    [TestMethod]
    public void EndingTheShowTwiceRestoresOnlyOnce()
    {
        // Arrange
        double initialBrightness = 60;
        double handSetBrightness = 25;
        double expectedBrightness = handSetBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        ShowState show = NewShow(registry);
        show.Start();
        show.End();
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        bool ended = show.End();

        // Assert
        Assert.IsFalse(ended);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Ending a show where lights were added during it should not change the
    /// new lights.
    /// </summary>
    [TestMethod]
    public void LightsAddedDuringTheShowAreNotChangedWhenItEnds()
    {
        // Arrange
        double expectedBrightness = 100;
        DeviceRegistry registry = new();
        ShowState show = NewShow(registry);
        show.Start();
        Lights late = NewLights(registry);

        // Act
        show.End();

        // Assert
        Assert.AreEqual(expectedBrightness, late.TargetBrightness);
    }

    /// <summary>
    /// Running a new show should restore the brightness from before that show.
    /// </summary>
    [TestMethod]
    public void ANewShowRestoresToTheLevelFromBeforeThatShow()
    {
        // Arrange
        double firstBrightness = 60;
        double secondBrightness = 90;
        double expectedBrightness = secondBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, firstBrightness)], registry);
        ShowState show = NewShow(registry);
        show.Start();
        show.End();
        LightsManager.SetBrightness([(lights, secondBrightness)], registry);

        // Act
        show.Start();
        show.End();

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    // The set level command

    /// <summary>
    /// Setting a level with a valid value should store it and bump the version.
    /// </summary>
    [TestMethod]
    public void SettingTheLevelStoresItAndBumpsTheVersion()
    {
        // Arrange
        double expectedBrightness = 45;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;

        // Act
        LightsManager.SetBrightness([(lights, expectedBrightness)], registry);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting a level outside zero to one hundred should refuse the value and
    /// keep the version.
    /// </summary>
    [TestMethod]
    public void ALevelOutsideZeroToOneHundredIsRefused()
    {
        // Arrange
        double initialBrightness = 40;
        double expectedBrightness = initialBrightness;
        double[] invalidLevels = [150, -5, double.NaN];
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        LightsManager.SetBrightness([(lights, invalidLevels[0])], registry);
        LightsManager.SetBrightness([(lights, invalidLevels[1])], registry);
        LightsManager.SetBrightness([(lights, invalidLevels[2])], registry);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting a level below the lights minimum should hold it at the minimum.
    /// </summary>
    [TestMethod]
    public void ALevelBelowTheLightsMinimumIsHeldAtTheMinimum()
    {
        // Arrange
        double minimumBrightness = 10;
        double requestedBrightness = 4;
        double expectedBrightness = minimumBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry, minimum: (ushort)minimumBrightness);

        // Act
        LightsManager.SetBrightness([(lights, requestedBrightness)], registry);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Setting the same level again should not bump the version.
    /// </summary>
    [TestMethod]
    public void SettingTheSameLevelAgainDoesNotBumpTheVersion()
    {
        // Arrange
        double brightness = 45;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, brightness)], registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        LightsManager.SetBrightness([(lights, brightness)], registry);

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Polling the data file after the operator sets a level should keep the
    /// requested target and only update the reading.
    /// </summary>
    [TestMethod]
    public void TheLevelAskedForSurvivesAPollOfTheDataFile()
    {
        // Arrange
        double requestedBrightness = 45;
        double expectedTargetBrightness = requestedBrightness;
        double expectedReadingBrightness = 1.5;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, requestedBrightness)], registry);

        // Act
        DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(expectedTargetBrightness, lights.TargetBrightness);
        Assert.AreEqual(expectedReadingBrightness, lights.Brightness);
    }

    /// <summary>
    /// Setting the level below the maximum should mark the lights as dimmed,
    /// and setting it to the maximum should clear the flag.
    /// </summary>
    [TestMethod]
    public void LightsBelowTheirMaximumCountAsDimmed()
    {
        // Arrange
        double dimmedBrightness = 30;
        double fullBrightness = 100;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);

        // Act
        LightsManager.SetBrightness([(lights, dimmedBrightness)], registry);
        bool isDimmedAtLowerLevel = lights.IsDimmed;
        LightsManager.SetBrightness([(lights, fullBrightness)], registry);
        bool isDimmedAtFullLevel = lights.IsDimmed;

        // Assert
        Assert.IsTrue(isDimmedAtLowerLevel);
        Assert.IsFalse(isDimmedAtFullLevel);
    }

    [TestMethod]
    public void MaxBrightnessClampsCurrentAndTargetBrightness()
    {
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(new CreateLightsArgs(0, 90, null, null, null,
            DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))), registry)!;

        Assert.AreEqual((ushort)90, lights.MaximumBrightness);
        Assert.AreEqual(90, lights.TargetBrightness);
        Assert.AreEqual(90, lights.Brightness);
    }
}

