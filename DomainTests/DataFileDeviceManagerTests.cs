namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for managing all forms of data file devices.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class DataFileDeviceManagerTests
{
    /// <summary>
    /// Creating every data-file device with valid arguments should subscribe
    /// each device with the given arguments.
    /// </summary>
    [TestMethod]
    public void CreateEveryDataFileDeviceSubscribesItWithTheGivenArguments()
    {
        // Arrange
        DeviceRegistry registry = new();
        int expectedDeviceCount = 4;
        SpeakerPlacement expectedSpeakerPlacement = SpeakerPlacements.Surround;
        double expectedSpeakerMaxVolume = 70;
        double expectedTargetTemperature = 19;
        string expectedSpeakerPath = DataFilePaths.StereoSpeaker(expectedSpeakerPlacement);
        string expectedSpeakerName = nameof(StereoSpeaker);

        // Act
        StereoSpeaker? speaker = StereoSpeakerManager.CreateDevice(
            new CreateStereoSpeakerArgs(expectedSpeakerPlacement, MaxVolume: expectedSpeakerMaxVolume), registry);
        Projector? projector = ProjectorManager.CreateDevice(new CreateProjectorArgs(), registry);
        AirConditioner? ac = AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(TargetTemperature: expectedTargetTemperature), registry);
        MotionSensor? sensor = MotionSensorManager.CreateDevice(new CreateMotionSensorArgs(), registry);

        // Assert
        // Every device was created.
        Assert.IsNotNull(speaker);
        Assert.IsNotNull(projector);
        Assert.IsNotNull(ac);
        Assert.IsNotNull(sensor);

        // Every created device was subscribed.
        Assert.HasCount(expectedDeviceCount, registry.GetDevicesOfType<DataFileDevice>());

        // Every device kept the arguments it was created with.
        Assert.AreEqual(expectedSpeakerPlacement.Position, speaker.Position);
        Assert.AreEqual(expectedSpeakerPlacement.Focus, speaker.FocusPosition);
        Assert.AreEqual(expectedSpeakerMaxVolume, speaker.MaxVolume);
        Assert.AreEqual(expectedTargetTemperature, ac.TargetTemperature);
        Assert.AreEqual(expectedSpeakerPath, speaker.DataFilePath);
        Assert.AreEqual(expectedSpeakerName, speaker.Name);
    }

    /// <summary>
    /// Removing every data-file device where each manager handles its own type
    /// should unsubscribe only the matching device type.
    /// </summary>
    [TestMethod]
    public void RemoveEveryDataFileDeviceUnsubscribesOnlyTheMatchingType()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker speaker = StereoSpeakerManager.CreateDevice(
            new CreateStereoSpeakerArgs(SpeakerPlacements.Surround, MaxVolume: 70), registry)!;
        Projector projector = ProjectorManager.CreateDevice(new CreateProjectorArgs(), registry)!;
        AirConditioner ac = AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(TargetTemperature: 19), registry)!;
        MotionSensor sensor = MotionSensorManager.CreateDevice(new CreateMotionSensorArgs(), registry)!;

        // Act
        bool removedWithWrongManager = ProjectorManager.RemoveDevice(speaker.Guid, registry);
        bool removedSpeaker = StereoSpeakerManager.RemoveDevice(speaker.Guid, registry);
        bool removedProjector = ProjectorManager.RemoveDevice(projector, registry);
        bool removedAirConditioner = AirConditionerManager.RemoveDevice(ac.Guid, registry);
        bool removedMotionSensor = MotionSensorManager.RemoveDevice(sensor.Guid, registry);
        bool removedMotionSensorAgain = MotionSensorManager.RemoveDevice(sensor.Guid, registry);
        IReadOnlyList<Device> remaining = registry.GetDevices();

        // Assert: each manager only removes its own device type.
        Assert.IsFalse(removedWithWrongManager);
        Assert.IsTrue(removedSpeaker);
        Assert.IsTrue(removedProjector);
        Assert.IsTrue(removedAirConditioner);
        Assert.IsTrue(removedMotionSensor);
        Assert.IsFalse(removedMotionSensorAgain);
        Assert.IsEmpty(remaining);
    }

    /// <summary>
    /// Getting a device from the wrong manager should return null instead of a
    /// device of another type.
    /// </summary>
    [TestMethod]
    public void GetDeviceReturnsOnlyTheMatchingType()
    {
        // Arrange
        DeviceRegistry registry = new();
        Projector projector = ProjectorManager.CreateDevice(new CreateProjectorArgs(), registry)!; //Used in assert

        // Act
        Projector? foundProjector = ProjectorManager.GetDevice(projector.Guid, registry);
        MotionSensor? foundMotionSensor = MotionSensorManager.GetDevice(projector.Guid, registry);

        // Assert
        Assert.AreSame(projector, foundProjector);
        Assert.IsNull(foundMotionSensor);
    }

    /// <summary>
    /// Creating lights with a given data file should read the brightness from
    /// that file.
    /// </summary>
    [TestMethod]
    public void LightsUseTheGivenDataFile()
    {
        // Arrange
        double expectedBrightness = 42;
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,42,%,Ok");
        string expectedDataFilePath = path;
        DeviceRegistry registry = new();

        // Act
        Lights? lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, null, null, null, path), registry);
        lights?.Read();

        // Assert
        Assert.IsNotNull(lights);
        Assert.AreEqual(expectedDataFilePath, lights.DataFilePath);
        Assert.AreEqual(expectedBrightness, lights.Brightness);
    }
}
