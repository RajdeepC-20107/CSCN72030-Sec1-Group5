namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for air conditioner object manipulation.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class AirConditionerTests
{
    /// <summary>
    /// Creates an air conditioner subscribed to the registry with a three-line
    /// data file.
    /// </summary>
    private static AirConditioner NewAirConditioner(DeviceRegistry registry) =>
        AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(null, DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;

    /// <summary>
    /// Creating an air conditioner with a target outside the allowed range
    /// should refuse the device and keep the version.
    /// </summary>
    [TestMethod]
    public void CreatingWithTargetOutsideTheRangeReturnsNull()
    {
        // Arrange
        double invalidTarget = 99;
        DeviceRegistry registry = new();
        int versionBefore = registry.Version;

        // Act
        AirConditioner? ac = AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(invalidTarget), registry);

        // Assert
        Assert.IsNull(ac);
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// Setting a target temperature in range should store it and bump the
    /// version.
    /// </summary>
    [TestMethod]
    public void TargetTemperatureInRangeIsSetAndBumpsTheVersion()
    {
        // Arrange
        double expectedTargetTemperature = 20;
        DeviceRegistry registry = new(); 
        AirConditioner ac = NewAirConditioner(registry); 
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;

        // Act
        AirConditionerManager.SetTargetTemperature([(ac, expectedTargetTemperature)], registry);

        // Assert
        Assert.AreEqual(expectedTargetTemperature, ac.TargetTemperature);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting a target temperature outside the allowed range should refuse
    /// the value and keep the version.
    /// </summary>
    [TestMethod]
    public void TargetTemperatureOutsideTheRangeIsRefused()
    {
        // Arrange
        double expectedTargetTemperature = 21; // The air conditioner's default target.
        double[] invalidTemperatures = [15.9, 30.1, double.NaN];
        DeviceRegistry registry = new(); 
        AirConditioner ac = NewAirConditioner(registry); 
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        foreach (double invalidTemperature in invalidTemperatures)
        {
            AirConditionerManager.SetTargetTemperature([(ac, invalidTemperature)], registry);
        }

        // Assert
        Assert.AreEqual(expectedTargetTemperature, ac.TargetTemperature);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting a target temperature at the edges of the allowed range should
    /// accept both values.
    /// </summary>
    [TestMethod]
    public void TargetTemperatureAtTheEdgesIsAccepted()
    {
        // Arrange
        double expectedMinimum = AirConditioner.MIN_TARGET_TEMPERATURE;
        double expectedMaximum = AirConditioner.MAX_TARGET_TEMPERATURE;
        DeviceRegistry registry = new();
        AirConditioner ac = NewAirConditioner(registry);

        // Act
        AirConditionerManager.SetTargetTemperature([(ac, expectedMinimum)], registry);
        double targetAtMinimum = ac.TargetTemperature; 
        AirConditionerManager.SetTargetTemperature([(ac, expectedMaximum)], registry);
        double targetAtMaximum = ac.TargetTemperature; 

        // Assert
        Assert.AreEqual(expectedMinimum, targetAtMinimum);
        Assert.AreEqual(expectedMaximum, targetAtMaximum);
    }

    /// <summary>
    /// Setting the target temperature to its current value should keep the
    /// version.
    /// </summary>
    [TestMethod]
    public void SettingTheSameTargetKeepsTheVersion()
    {
        // Arrange
        double targetTemperature = 21;
        DeviceRegistry registry = new(); 
        AirConditioner ac = NewAirConditioner(registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        AirConditionerManager.SetTargetTemperature([(ac, targetTemperature)], registry);

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Polling the sensor value and then changing the target should leave the
    /// temperature reading as the sensor value.
    /// </summary>
    [TestMethod]
    public void TheTemperatureReadingStaysTheSensorValueWhenTheTargetChanges()
    {
        // Arrange
        double expectedTemperature = 1.5;
        double expectedTargetTemperature = 20;
        DeviceRegistry registry = new();
        AirConditioner ac = NewAirConditioner(registry);
        DevicePoller.PollOnce(registry);

        // Act
        AirConditionerManager.SetTargetTemperature([(ac, expectedTargetTemperature)], registry);

        // Assert
        Assert.AreEqual(expectedTemperature, ac.Temperature);
        Assert.AreEqual(expectedTargetTemperature, ac.TargetTemperature);
    }

    /// <summary>
    /// Setting a target temperature where the air conditioner is not
    /// subscribed should leave it unchanged and keep the version.
    /// </summary>
    [TestMethod]
    public void TargetTemperatureIgnoresAirConditionersThatAreNotSubscribed()
    {
        // Arrange
        double targetTemperature = 18;
        double expectedTargetTemperature = 21; // The air conditioner's default target.
        DeviceRegistry registry = new();
        AirConditioner stranger = new();
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        AirConditionerManager.SetTargetTemperature([(stranger, targetTemperature)], registry);

        // Assert
        Assert.AreEqual(expectedTargetTemperature, stranger.TargetTemperature);
        Assert.AreEqual(expectedVersion, registry.Version);
    }
}
