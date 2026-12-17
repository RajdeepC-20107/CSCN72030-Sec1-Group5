namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for manipulation of projector objects.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class ProjectorTests
{
    /// <summary>
    /// Creates a projector subscribed to the registry with a three-line data
    /// file.
    /// </summary>
    private static Projector NewProjector(DeviceRegistry registry) =>
        ProjectorManager.CreateDevice(
            new CreateProjectorArgs(DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;

    // Projector power

    /// <summary>
    /// Pressing power on an off projector should turn it on and bump the
    /// version.
    /// </summary>
    [TestMethod]
    public void PressingPowerTurnsAnOffProjectorOnAndBumpsTheVersion()
    {
        // Arrange
        bool expectedPowerOn = true;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;

        // Act
        ProjectorManager.SetPower([(projector, expectedPowerOn)], registry);

        // Assert
        Assert.IsTrue(projector.PowerOn);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Pressing power on an on projector should turn it back off.
    /// </summary>
    [TestMethod]
    public void PowerCanBeTurnedBackOff()
    {
        // Arrange
        bool expectedPowerOff = false;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);

        // Act
        ProjectorManager.SetPower([(projector, expectedPowerOff)], registry);

        // Assert
        Assert.IsFalse(projector.PowerOn);
    }

    /// <summary>
    /// Setting the power to its current value should keep the version.
    /// </summary>
    [TestMethod]
    public void SettingTheSamePowerKeepsTheVersion()
    {
        // Arrange
        bool powerOn = false;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        ProjectorManager.SetPower([(projector, powerOn)], registry);

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting power where the projector is not subscribed should leave it
    /// unchanged and keep the version.
    /// </summary>
    [TestMethod]
    public void PowerIgnoresProjectorsThatAreNotSubscribed()
    {
        // Arrange
        bool powerOn = true;
        DeviceRegistry registry = new();
        Projector stranger = new();
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        ProjectorManager.SetPower([(stranger, powerOn)], registry);

        // Assert
        Assert.IsFalse(stranger.PowerOn);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    // Projector brightness

    /// <summary>
    /// Setting brightness while the projector is on should store the requested
    /// target and bump the version.
    /// </summary>
    [TestMethod]
    public void BrightnessIsSetWhenTheProjectorIsOn()
    {
        // Arrange
        double firstBrightness = 80;
        double expectedBrightness = 60;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;

        // Act
        ProjectorManager.SetBrightness([(projector, firstBrightness)], registry);
        ProjectorManager.SetBrightness([(projector, expectedBrightness)], registry);

        // Assert
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting brightness above one hundred should refuse the value and change
    /// nothing.
    /// </summary>
    [TestMethod]
    public void BrightnessOverOneHundredIsRefusedAndNothingChanges()
    {
        // Arrange
        double initialBrightness = 70;
        double invalidBrightness = 150;
        double expectedBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        ProjectorManager.SetBrightness([(projector, initialBrightness)], registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        ProjectorManager.SetBrightness([(projector, invalidBrightness)], registry);

        // Assert
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting negative or non-finite brightness should refuse the value.
    /// </summary>
    [TestMethod]
    public void NegativeAndNotANumberBrightnessAreRefused()
    {
        // Arrange
        double initialBrightness = 70;
        double[] invalidBrightnesses = [-1, double.NaN];
        double expectedBrightness = initialBrightness;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        ProjectorManager.SetBrightness([(projector, initialBrightness)], registry);

        // Act
        foreach (double invalidBrightness in invalidBrightnesses)
        {
            ProjectorManager.SetBrightness([(projector, invalidBrightness)], registry);
        }

        // Assert
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
    }

    /// <summary>
    /// Setting brightness to the edges of the allowed range should accept both
    /// values.
    /// </summary>
    [TestMethod]
    public void BrightnessAtTheEdgesIsAccepted()
    {
        // Arrange
        double expectedMinimum = 0;
        double expectedMaximum = 100;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);

        // Act
        ProjectorManager.SetBrightness([(projector, expectedMinimum)], registry);
        double brightnessAtMinimum = projector.TargetBrightness;
        ProjectorManager.SetBrightness([(projector, expectedMaximum)], registry);
        double brightnessAtMaximum = projector.TargetBrightness;

        // Assert
        Assert.AreEqual(expectedMinimum, brightnessAtMinimum);
        Assert.AreEqual(expectedMaximum, brightnessAtMaximum);
    }

    /// <summary>
    /// Setting brightness while the projector is off should refuse the value
    /// and keep the version.
    /// </summary>
    [TestMethod]
    public void BrightnessIsRefusedWhileTheProjectorIsOff()
    {
        // Arrange
        double requestedBrightness = 40;
        double expectedBrightness = 80; // The projector's default target.
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        ProjectorManager.SetBrightness([(projector, requestedBrightness)], registry);

        // Assert
        Assert.AreEqual(expectedBrightness, projector.TargetBrightness);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Polling a projector after the operator sets brightness should not
    /// overwrite the requested target.
    /// </summary>
    [TestMethod]
    public void ThePollDoesNotOverwriteTheBrightnessTheOperatorAskedFor()
    {
        // Arrange
        double requestedBrightness = 55;
        double expectedTargetBrightness = requestedBrightness;
        double expectedReadingBrightness = 1.5;
        DeviceRegistry registry = new();
        Projector projector = NewProjector(registry);
        ProjectorManager.SetPower([(projector, true)], registry);
        ProjectorManager.SetBrightness([(projector, requestedBrightness)], registry);

        // Act
        DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(expectedTargetBrightness, projector.TargetBrightness);
        Assert.AreEqual(expectedReadingBrightness, projector.Brightness);
    }
}
