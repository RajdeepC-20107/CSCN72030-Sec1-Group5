namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for the lighting automation system.
/// </summary>
[TestClass]
public sealed class LightingAutomationTests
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
    /// </summary>
    private static MotionSensor NewSensor(DeviceRegistry registry, params int[] masks) =>
        MotionSensorManager.CreateDevice(
            new CreateMotionSensorArgs(DataFileTestHelper.WriteFile(
                masks.Select((mask, i) => $"2026-11-16T19:00:{i:00},{mask},seats,Ok").ToArray())),
            registry)!;

    /// <summary>
    /// Polls the registry once and lets the automation observe the new
    /// readings.
    /// </summary>
    private static void Poll(DeviceRegistry registry, LightingAutomation automation)
    {
        DevicePoller.PollOnce(registry);
        automation.Observe();
    }

    // Dimming when the show starts

    /// <summary>
    /// Starting a show while the lights are at sixty should dim them to the
    /// dim level.
    /// </summary>
    [TestMethod]
    public void LightsAtSixtyDimToFifteenWhenTheShowStarts()
    {
        // Arrange
        double initialBrightness = 60;
        double expectedBrightness = LightingAutomation.DIM_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        LightingAutomation automation = new(registry);

        // Act
        automation.StartShow();

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
        Assert.IsTrue(lights.IsDimmed);
        Assert.IsTrue(automation.ShowPlaying);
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
        LightingAutomation automation = new(registry);

        // Act
        automation.StartShow();

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Starting a show while the lights are already below the dim level should
    /// leave them where they are.
    /// </summary>
    [TestMethod]
    public void LightsAlreadyDimmerThanTheDIM_LEVELStayWhereTheyAre()
    {
        // Arrange
        double initialBrightness = 8;
        double expectedBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);

        // Act
        new LightingAutomation(registry).StartShow();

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
        double expectedBrightness = LightingAutomation.DIM_LEVEL;
        DeviceRegistry registry = new();
        Lights first = NewLights(registry);
        Lights second = NewLights(registry);

        // Act
        new LightingAutomation(registry).StartShow();

        // Assert
        Assert.AreEqual(expectedBrightness, first.TargetBrightness);
        Assert.AreEqual(expectedBrightness, second.TargetBrightness);
    }

    /// <summary>
    /// Starting a show that is already playing should do nothing.
    /// </summary>
    [TestMethod]
    public void StartingAShowThatIsAlreadyPlayingDoesNothing()
    {
        // Arrange
        double handSetBrightness = 40;
        double expectedBrightness = handSetBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        bool started = automation.StartShow();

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
        LightingAutomation automation = new(new DeviceRegistry());

        // Act
        bool started = automation.StartShow();

        // Assert
        Assert.IsTrue(started);
        Assert.IsTrue(automation.ShowPlaying);
    }

    // Rising on motion

    /// <summary>
    /// Polling a seat sensor that reports new movement during the show should
    /// raise the lights to the motion level.
    /// </summary>
    [TestMethod]
    public void MovementDuringTheShowRaisesTheLights()
    {
        // Arrange
        double expectedMOTION_LEVEL = LightingAutomation.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation); // Observe the starting occupancy.

        // Act
        Poll(registry, automation);

        // Assert
        Assert.AreEqual(expectedMOTION_LEVEL, lights.TargetBrightness);
    }

    /// <summary>
    /// Polling a seat sensor with no new movement during the show should leave
    /// the lights dimmed.
    /// </summary>
    [TestMethod]
    public void NoMovementLeavesTheLightsDimmed()
    {
        // Arrange
        double expectedBrightness = LightingAutomation.DIM_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 3, 3, 3);
        LightingAutomation automation = new(registry);
        Poll(registry, automation);
        automation.StartShow();

        // Act
        Poll(registry, automation);
        Poll(registry, automation);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Polling movement before the show starts should not change the lights.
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
        NewSensor(registry, 0, 1, 3);
        LightingAutomation automation = new(registry);

        // Act
        Poll(registry, automation);
        Poll(registry, automation);
        Poll(registry, automation);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Starting a show after earlier movement should not count that movement
    /// as movement during the show.
    /// </summary>
    [TestMethod]
    public void MovementFromBeforeTheShowDoesNotCountAsMovementDuringIt()
    {
        // Arrange
        double expectedDIM_LEVEL = LightingAutomation.DIM_LEVEL;
        double expectedMOTION_LEVEL = LightingAutomation.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1, 1, 3);
        LightingAutomation automation = new(registry);
        Poll(registry, automation);
        Poll(registry, automation);
        automation.StartShow();

        // Act
        Poll(registry, automation);
        double brightnessAfterStart = lights.TargetBrightness;
        Poll(registry, automation);
        double brightnessAfterMovement = lights.TargetBrightness;

        // Assert
        Assert.AreEqual(expectedDIM_LEVEL, brightnessAfterStart);
        Assert.AreEqual(expectedMOTION_LEVEL, brightnessAfterMovement);
    }

    /// <summary>
    /// Polling movement after the show ends should not change the lights.
    /// </summary>
    [TestMethod]
    public void MovementAfterTheShowEndsDoesNotChangeTheLights()
    {
        // Arrange
        double expectedBrightness = 100;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        automation.EndShow();

        // Act
        Poll(registry, automation);

        // Assert
        Assert.IsFalse(automation.ShowPlaying);
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Polling movement while the lights are already brighter than the motion
    /// level should not lower them.
    /// </summary>
    [TestMethod]
    public void LightsAlreadyBrighterThanTheMOTION_LEVELAreNotLowered()
    {
        // Arrange
        double handSetBrightness = 85;
        double expectedBrightness = handSetBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        Poll(registry, automation);

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Observing with no seat sensors should report no change.
    /// </summary>
    [TestMethod]
    public void ObservingWithNoSensorsDoesNothing()
    {
        // Arrange
        double expectedBrightness = LightingAutomation.DIM_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();

        // Act
        bool observed = automation.Observe();
        double actualBrightness = lights.TargetBrightness;

        // Assert
        Assert.IsFalse(observed);
        Assert.AreEqual(expectedBrightness, actualBrightness);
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
        double handSetBrightness = 40; //Used in assert
        double expectedMOTION_LEVEL = LightingAutomation.MOTION_LEVEL;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 0, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        Poll(registry, automation);
        Poll(registry, automation);
        double brightnessAfterNoMovement = lights.TargetBrightness;
        Poll(registry, automation);
        double brightnessAfterMovement = lights.TargetBrightness;

        // Assert
        Assert.AreEqual(handSetBrightness, brightnessAfterNoMovement);
        Assert.AreEqual(expectedMOTION_LEVEL, brightnessAfterMovement);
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
        double expectedDIM_LEVEL = LightingAutomation.DIM_LEVEL;
        double expectedRestoredBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        double brightnessDuringShow = lights.TargetBrightness;

        // Act
        automation.EndShow();

        // Assert
        Assert.AreEqual(expectedDIM_LEVEL, brightnessDuringShow);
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
        double expectedMOTION_LEVEL = LightingAutomation.MOTION_LEVEL;
        double expectedRestoredBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        NewSensor(registry, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        Poll(registry, automation);
        double brightnessDuringShow = lights.TargetBrightness;

        // Act
        automation.EndShow();

        // Assert
        Assert.AreEqual(expectedMOTION_LEVEL, brightnessDuringShow);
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
        LightingAutomation automation = new(registry);
        automation.StartShow();
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        automation.EndShow();

        // Assert
        Assert.AreEqual(expectedBrightness, lights.TargetBrightness);
    }

    /// <summary>
    /// Ending a show where the lights were already below the dim level should
    /// leave them unchanged and keep the version.
    /// </summary>
    [TestMethod]
    public void EndingTheShowKeepsALevelThatWasAlreadyDimmerThanTheDIM_LEVEL()
    {
        // Arrange
        double initialBrightness = 8;
        double expectedBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, initialBrightness)], registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        automation.EndShow();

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
        LightingAutomation automation = new(registry);
        automation.StartShow();
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;

        // Act
        automation.EndShow();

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
        LightingAutomation automation = new(registry);
        automation.StartShow();
        automation.EndShow();
        LightsManager.SetBrightness([(lights, handSetBrightness)], registry);

        // Act
        bool ended = automation.EndShow();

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
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Lights late = NewLights(registry);

        // Act
        automation.EndShow();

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
        LightingAutomation automation = new(registry);
        automation.StartShow();
        automation.EndShow();
        LightsManager.SetBrightness([(lights, secondBrightness)], registry);

        // Act
        automation.StartShow();
        automation.EndShow();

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
}
