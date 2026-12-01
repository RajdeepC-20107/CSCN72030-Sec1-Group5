namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class LightingAutomationTests
{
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

    private static void Poll(DeviceRegistry registry, LightingAutomation automation)
    {
        DevicePoller.PollOnce(registry);
        automation.Observe();
    }

    // Dimming when the show starts

    [TestMethod]
    public void LightsAtSixtyDimToFifteenWhenTheShowStarts()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 60)], registry);
        LightingAutomation automation = new(registry);

        automation.StartShow();

        Assert.AreEqual(15, lights.TargetBrightness);
        Assert.IsTrue(lights.IsDimmed);
        Assert.IsTrue(automation.ShowPlaying);
    }

    [TestMethod]
    public void StartingTheShowBumpsTheRegistryVersion()
    {
        DeviceRegistry registry = new();
        NewLights(registry);
        int before = registry.Version;

        new LightingAutomation(registry).StartShow();

        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void LightsAlreadyDimmerThanTheDimLevelStayWhereTheyAre()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 8)], registry);

        new LightingAutomation(registry).StartShow();

        Assert.AreEqual(8, lights.TargetBrightness);
    }

    [TestMethod]
    public void EveryLightDimsWhenTheShowStarts()
    {
        DeviceRegistry registry = new();
        Lights first = NewLights(registry);
        Lights second = NewLights(registry);

        new LightingAutomation(registry).StartShow();

        Assert.AreEqual(15, first.TargetBrightness);
        Assert.AreEqual(15, second.TargetBrightness);
    }

    [TestMethod]
    public void StartingAShowThatIsAlreadyPlayingDoesNothing()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        LightsManager.SetBrightness([(lights, 40)], registry);

        bool started = automation.StartShow();

        Assert.IsFalse(started);
        Assert.AreEqual(40, lights.TargetBrightness);
    }

    [TestMethod]
    public void TheShowCanStartWithNoLightsRegistered()
    {
        LightingAutomation automation = new(new DeviceRegistry());

        Assert.IsTrue(automation.StartShow());
        Assert.IsTrue(automation.ShowPlaying);
    }

    // Rising on motion

    [TestMethod]
    public void MovementDuringTheShowRaisesTheLights()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        Assert.AreEqual(15, lights.TargetBrightness);

        Poll(registry, automation);

        Assert.AreEqual(LightingAutomation.MotionLevel, lights.TargetBrightness);
    }

    [TestMethod]
    public void NoMovementLeavesTheLightsDimmed()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 3, 3, 3);
        LightingAutomation automation = new(registry);
        Poll(registry, automation);
        automation.StartShow();

        Poll(registry, automation);
        Poll(registry, automation);

        Assert.AreEqual(15, lights.TargetBrightness);
    }

    [TestMethod]
    public void MovementBeforeTheShowDoesNotChangeTheLights()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 30)], registry);
        NewSensor(registry, 0, 1, 3);
        LightingAutomation automation = new(registry);

        Poll(registry, automation);
        Poll(registry, automation);
        Poll(registry, automation);

        Assert.AreEqual(30, lights.TargetBrightness);
    }

    [TestMethod]
    public void MovementFromBeforeTheShowDoesNotCountAsMovementDuringIt()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1, 1, 3);
        LightingAutomation automation = new(registry);
        Poll(registry, automation);
        Poll(registry, automation);
        automation.StartShow();

        Poll(registry, automation);
        Assert.AreEqual(15, lights.TargetBrightness);

        Poll(registry, automation);
        Assert.AreEqual(LightingAutomation.MotionLevel, lights.TargetBrightness);
    }

    [TestMethod]
    public void MovementAfterTheShowEndsDoesNotChangeTheLights()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        automation.EndShow();

        Poll(registry, automation);

        Assert.IsFalse(automation.ShowPlaying);
        Assert.AreEqual(100, lights.TargetBrightness);
    }

    [TestMethod]
    public void LightsAlreadyBrighterThanTheMotionLevelAreNotLowered()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        LightsManager.SetBrightness([(lights, 85)], registry);

        Poll(registry, automation);

        Assert.AreEqual(85, lights.TargetBrightness);
    }

    [TestMethod]
    public void ObservingWithNoSensorsDoesNothing()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();

        Assert.IsFalse(automation.Observe());
        Assert.AreEqual(15, lights.TargetBrightness);
    }

    // A level set by hand

    [TestMethod]
    public void AHandSetLevelHoldsUntilTheNextEvent()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        NewSensor(registry, 0, 0, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        LightsManager.SetBrightness([(lights, 40)], registry);

        Poll(registry, automation);
        Poll(registry, automation);
        Assert.AreEqual(40, lights.TargetBrightness);

        Poll(registry, automation);
        Assert.AreEqual(LightingAutomation.MotionLevel, lights.TargetBrightness);
    }

    // Ending the show

    [TestMethod]
    public void EndingTheShowBringsTheLightsBackToTheirLevelFromBeforeIt()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 60)], registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Assert.AreEqual(15, lights.TargetBrightness);

        automation.EndShow();

        Assert.AreEqual(60, lights.TargetBrightness);
    }

    [TestMethod]
    public void EndingTheShowAfterTheLightsRoseOnMovementRestoresTheLevelFromBeforeIt()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 30)], registry);
        NewSensor(registry, 0, 1);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Poll(registry, automation);
        Poll(registry, automation);
        Assert.AreEqual(LightingAutomation.MotionLevel, lights.TargetBrightness);

        automation.EndShow();

        Assert.AreEqual(30, lights.TargetBrightness);
    }

    [TestMethod]
    public void EndingTheShowLeavesALevelSetByHandDuringItAlone()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 60)], registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        LightsManager.SetBrightness([(lights, 40)], registry);

        automation.EndShow();

        Assert.AreEqual(40, lights.TargetBrightness);
    }

    [TestMethod]
    public void EndingTheShowKeepsALevelThatWasAlreadyDimmerThanTheDimLevel()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 8)], registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        int before = registry.Version;

        automation.EndShow();

        Assert.AreEqual(8, lights.TargetBrightness);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void EndingTheShowBumpsTheVersionWhenLightsAreRestored()
    {
        DeviceRegistry registry = new();
        NewLights(registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        int before = registry.Version;

        automation.EndShow();

        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void EndingTheShowTwiceRestoresOnlyOnce()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 60)], registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        automation.EndShow();
        LightsManager.SetBrightness([(lights, 25)], registry);

        bool ended = automation.EndShow();

        Assert.IsFalse(ended);
        Assert.AreEqual(25, lights.TargetBrightness);
    }

    [TestMethod]
    public void LightsAddedDuringTheShowAreNotChangedWhenItEnds()
    {
        DeviceRegistry registry = new();
        LightingAutomation automation = new(registry);
        automation.StartShow();
        Lights late = NewLights(registry);

        automation.EndShow();

        Assert.AreEqual(100, late.TargetBrightness);
    }

    [TestMethod]
    public void ANewShowRestoresToTheLevelFromBeforeThatShow()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 60)], registry);
        LightingAutomation automation = new(registry);
        automation.StartShow();
        automation.EndShow();
        LightsManager.SetBrightness([(lights, 90)], registry);

        automation.StartShow();
        automation.EndShow();

        Assert.AreEqual(90, lights.TargetBrightness);
    }

    // The set level command

    [TestMethod]
    public void SettingTheLevelStoresItAndBumpsTheVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        int before = registry.Version;

        LightsManager.SetBrightness([(lights, 45)], registry);

        Assert.AreEqual(45, lights.TargetBrightness);
        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void ALevelOutsideZeroToOneHundredIsRefused()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 40)], registry);
        int before = registry.Version;

        LightsManager.SetBrightness([(lights, 150)], registry);
        LightsManager.SetBrightness([(lights, -5)], registry);
        LightsManager.SetBrightness([(lights, double.NaN)], registry);

        Assert.AreEqual(40, lights.TargetBrightness);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void ALevelBelowTheLightsMinimumIsHeldAtTheMinimum()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry, minimum: 10);

        LightsManager.SetBrightness([(lights, 4)], registry);

        Assert.AreEqual(10, lights.TargetBrightness);
    }

    [TestMethod]
    public void SettingTheSameLevelAgainDoesNotBumpTheVersion()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 45)], registry);
        int before = registry.Version;

        LightsManager.SetBrightness([(lights, 45)], registry);

        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void TheLevelAskedForSurvivesAPollOfTheDataFile()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);
        LightsManager.SetBrightness([(lights, 45)], registry);

        DevicePoller.PollOnce(registry);

        Assert.AreEqual(45, lights.TargetBrightness);
        Assert.AreEqual(1.5, lights.Brightness);
    }

    [TestMethod]
    public void LightsBelowTheirMaximumCountAsDimmed()
    {
        DeviceRegistry registry = new();
        Lights lights = NewLights(registry);

        LightsManager.SetBrightness([(lights, 30)], registry);
        Assert.IsTrue(lights.IsDimmed);

        LightsManager.SetBrightness([(lights, 100)], registry);
        Assert.IsFalse(lights.IsDimmed);
    }
}
