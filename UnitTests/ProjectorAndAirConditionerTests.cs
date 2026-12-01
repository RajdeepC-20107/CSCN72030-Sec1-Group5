namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class ProjectorAndAirConditionerTests
{
    private static Projector NewProjector(DeviceRegistry registry) =>
        ProjectorManager.CreateDevice(
            new CreateProjectorArgs(DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;

    private static AirConditioner NewAirConditioner(DeviceRegistry registry) =>
        AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;

    // Projector power

    [TestMethod]
    public void PressingPowerTurnsAnOffProjectorOnAndBumpsTheVersion()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        int before = registry.Version;

        ProjectorManager.SetPower([(projector, true)], registry);

        Assert.IsTrue(projector.PowerOn);
        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void PowerCanBeTurnedBackOff()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);

        ProjectorManager.SetPower([(projector, false)], registry);

        Assert.IsFalse(projector.PowerOn);
    }

    [TestMethod]
    public void SettingTheSamePowerKeepsTheVersion()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        int before = registry.Version;

        ProjectorManager.SetPower([(projector, false)], registry);

        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void PowerIgnoresProjectorsThatAreNotSubscribed()
    {
        DeviceRegistry registry = new();
        Projector stranger = new();
        int before = registry.Version;

        ProjectorManager.SetPower([(stranger, true)], registry);

        Assert.IsFalse(stranger.PowerOn);
        Assert.AreEqual(before, registry.Version);
    }

    // Projector brightness

    [TestMethod]
    public void BrightnessIsSetWhenTheProjectorIsOn()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        int before = registry.Version;

        ProjectorManager.SetBrightness([(projector, 80)], registry);
        ProjectorManager.SetBrightness([(projector, 60)], registry);

        Assert.AreEqual(60, projector.TargetBrightness);
        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void BrightnessOverOneHundredIsRefusedAndNothingChanges()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        ProjectorManager.SetBrightness([(projector, 70)], registry);
        int before = registry.Version;

        ProjectorManager.SetBrightness([(projector, 150)], registry);

        Assert.AreEqual(70, projector.TargetBrightness);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void NegativeAndNotANumberBrightnessAreRefused()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        ProjectorManager.SetBrightness([(projector, 70)], registry);

        ProjectorManager.SetBrightness([(projector, -1)], registry);
        ProjectorManager.SetBrightness([(projector, double.NaN)], registry);

        Assert.AreEqual(70, projector.TargetBrightness);
    }

    [TestMethod]
    public void BrightnessAtTheEdgesIsAccepted()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);

        ProjectorManager.SetBrightness([(projector, 0)], registry);
        Assert.AreEqual(0, projector.TargetBrightness);

        ProjectorManager.SetBrightness([(projector, 100)], registry);
        Assert.AreEqual(100, projector.TargetBrightness);
    }

    [TestMethod]
    public void BrightnessIsRefusedWhileTheProjectorIsOff()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        int before = registry.Version;

        ProjectorManager.SetBrightness([(projector, 40)], registry);

        Assert.AreEqual(80, projector.TargetBrightness);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void ThePollDoesNotOverwriteTheBrightnessTheOperatorAskedFor()
    {
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        ProjectorManager.SetBrightness([(projector, 55)], registry);

        DevicePoller.PollOnce(registry);

        Assert.AreEqual(55, projector.TargetBrightness);
        Assert.AreEqual(1.5, projector.Brightness);
    }

    // Air conditioner target

    [TestMethod]
    public void TargetTemperatureInRangeIsSetAndBumpsTheVersion()
    {
        DeviceRegistry registry = new();
        AirConditioner ac = NewAirConditioner(registry);
        int before = registry.Version;

        AirConditionerManager.SetTargetTemperature([(ac, 20)], registry);

        Assert.AreEqual(20, ac.TargetTemperature);
        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void TargetTemperatureOutsideTheRangeIsRefused()
    {
        DeviceRegistry registry = new();
        AirConditioner ac = NewAirConditioner(registry);
        int before = registry.Version;

        AirConditionerManager.SetTargetTemperature([(ac, 15.9)], registry);
        AirConditionerManager.SetTargetTemperature([(ac, 30.1)], registry);
        AirConditionerManager.SetTargetTemperature([(ac, double.NaN)], registry);

        Assert.AreEqual(21, ac.TargetTemperature);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void TargetTemperatureAtTheEdgesIsAccepted()
    {
        DeviceRegistry registry = new();
        AirConditioner ac = NewAirConditioner(registry);

        AirConditionerManager.SetTargetTemperature([(ac, AirConditioner.MinTargetTemperature)], registry);
        Assert.AreEqual(16, ac.TargetTemperature);

        AirConditionerManager.SetTargetTemperature([(ac, AirConditioner.MaxTargetTemperature)], registry);
        Assert.AreEqual(30, ac.TargetTemperature);
    }

    [TestMethod]
    public void SettingTheSameTargetKeepsTheVersion()
    {
        DeviceRegistry registry = new();
        AirConditioner ac = NewAirConditioner(registry);
        int before = registry.Version;

        AirConditionerManager.SetTargetTemperature([(ac, 21)], registry);

        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void TheTemperatureReadingStaysTheSensorValueWhenTheTargetChanges()
    {
        DeviceRegistry registry = new();
        AirConditioner ac = NewAirConditioner(registry);
        DevicePoller.PollOnce(registry);

        AirConditionerManager.SetTargetTemperature([(ac, 20)], registry);

        Assert.AreEqual(1.5, ac.Temperature);
        Assert.AreEqual(20, ac.TargetTemperature);
    }

    [TestMethod]
    public void TargetTemperatureIgnoresAirConditionersThatAreNotSubscribed()
    {
        DeviceRegistry registry = new();
        AirConditioner stranger = new();
        int before = registry.Version;

        AirConditionerManager.SetTargetTemperature([(stranger, 18)], registry);

        Assert.AreEqual(21, stranger.TargetTemperature);
        Assert.AreEqual(before, registry.Version);
    }
}
