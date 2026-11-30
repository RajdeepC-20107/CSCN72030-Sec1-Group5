namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class DataFileDeviceManagerTests
{
    [TestMethod]
    public void CreateAndRemoveEveryDataFileDevice()
    {
        // Arrange
        DeviceRegistry registry = new();

        // Act
        StereoSpeaker? speaker = StereoSpeakerManager.CreateDevice(
            new CreateStereoSpeakerArgs(SpeakerPosition.Surround, MaxVolume: 70), registry);
        Projector? projector = ProjectorManager.CreateDevice(new CreateProjectorArgs(), registry);
        AirConditioner? ac = AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(TargetTemperature: 19), registry);
        MotionSensor? sensor = MotionSensorManager.CreateDevice(new CreateMotionSensorArgs(), registry);

        // Assert: created and subscribed with the given arguments.
        Assert.IsNotNull(speaker);
        Assert.IsNotNull(projector);
        Assert.IsNotNull(ac);
        Assert.IsNotNull(sensor);
        Assert.HasCount(4, registry.GetDevicesOfType<DataFileDevice>());
        Assert.AreEqual(SpeakerPosition.Surround, speaker.Position);
        Assert.AreEqual(70, speaker.MaxVolume);
        Assert.AreEqual(19, ac.TargetTemperature);
        Assert.AreEqual(DataFilePaths.StereoSpeaker(SpeakerPosition.Surround), speaker.DataFilePath);
        Assert.AreEqual(nameof(StereoSpeaker), speaker.Name);

        // Act + Assert: each manager only removes its own device type.
        Assert.IsFalse(ProjectorManager.RemoveDevice(speaker.Guid, registry));
        Assert.IsTrue(StereoSpeakerManager.RemoveDevice(speaker.Guid, registry));
        Assert.IsTrue(ProjectorManager.RemoveDevice(projector, registry));
        Assert.IsTrue(AirConditionerManager.RemoveDevice(ac.Guid, registry));
        Assert.IsTrue(MotionSensorManager.RemoveDevice(sensor, registry));
        Assert.IsFalse(MotionSensorManager.RemoveDevice(sensor, registry));
        Assert.IsEmpty(registry.GetDevices());
    }

    [TestMethod]
    public void GetDeviceReturnsOnlyTheMatchingType()
    {
        // Arrange
        DeviceRegistry registry = new();
        Projector projector = ProjectorManager.CreateDevice(new CreateProjectorArgs(), registry)!;

        // Act + Assert
        Assert.AreSame(projector, ProjectorManager.GetDevice(projector.Guid, registry));
        Assert.IsNull(MotionSensorManager.GetDevice(projector.Guid, registry));
    }

    [TestMethod]
    public void LightsUseTheGivenDataFile()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,42,%,Ok");
        DeviceRegistry registry = new();

        // Act
        Lights? lights = LightsManager.CreateDevice(
            new CreateLightsArgs(null, null, null, null, null, path), registry);
        lights?.Read();

        // Assert
        Assert.IsNotNull(lights);
        Assert.AreEqual(path, lights.DataFilePath);
        Assert.AreEqual(42, lights.Brightness);
    }
}
