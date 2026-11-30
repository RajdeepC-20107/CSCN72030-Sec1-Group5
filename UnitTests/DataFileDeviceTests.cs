namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class DataFileDeviceTests
{
    [TestMethod]
    public void PolledTenTimesReturnsOneReadingPerPollInFileOrder()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(10));
        Lights lights = new(path);

        // Act
        List<DeviceReading> readings = [];
        for (int i = 0; i < 10; i++)
        {
            readings.Add(lights.Read());
        }

        // Assert
        Assert.HasCount(10, readings);
        for (int i = 0; i < 10; i++)
        {
            Assert.AreEqual(i + 1.5, readings[i].Value);
            Assert.AreEqual(DeviceStatus.Ok, readings[i].Status);
            Assert.AreEqual(lights.Guid, readings[i].DeviceGuid);
        }
    }

    [TestMethod]
    public void PolledPastTheEndLoopsBackToLineOne()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(10));
        AirConditioner ac = new(path);

        for (int i = 0; i < 10; i++)
        {
            ac.Read();
        }

        // Act
        DeviceReading eleventh = ac.Read();

        // Assert
        Assert.AreEqual(1.5, eleventh.Value);
        Assert.AreEqual(1.5, ac.Temperature);
    }

    [TestMethod]
    public void MissingFileReportsFaultWithoutThrowing()
    {
        // Arrange
        Projector projector = new(DataFileTestHelper.NewPath());

        // Act
        DeviceReading reading = projector.Read();

        // Assert
        Assert.AreEqual(DeviceStatus.Fault, reading.Status);
        Assert.AreEqual(DeviceStatus.Fault, projector.Status);
        Assert.AreEqual(reading, projector.LastReading);
        Assert.AreEqual(projector.Guid, reading.DeviceGuid);
        Assert.IsNotNull(reading.Detail);
    }

    [TestMethod]
    public void CorruptFileReportsFaultWithoutThrowing()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,40.0,%,Ok",
            "garbage"
        );
        StereoSpeaker speaker = new(SpeakerPosition.Center, path);

        // Act
        DeviceReading reading = speaker.Read();

        // Assert
        Assert.AreEqual(DeviceStatus.Fault, reading.Status);
        Assert.AreEqual(DeviceStatus.Fault, speaker.Status);
    }

    [TestMethod]
    public void FaultClearsOnceTheFileIsFixed()
    {
        // Arrange
        string path = DataFileTestHelper.NewPath();
        Lights lights = new(path);
        Assert.AreEqual(DeviceStatus.Fault, lights.Read().Status);

        // Act
        File.WriteAllLines(path, ["2026-11-16T19:00:00,55,%,Ok"]);
        DeviceReading reading = lights.Read();

        // Assert
        Assert.AreEqual(DeviceStatus.Ok, reading.Status);
        Assert.AreEqual(DeviceStatus.Ok, lights.Status);
        Assert.AreEqual(55, lights.Brightness);
    }

    [TestMethod]
    public void StatusFromTheFileIsPassedThrough()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,80,%,Ok",
            "2026-11-16T19:00:01,0,%,NoPower"
        );
        Projector projector = new(path);

        // Act
        projector.Read();
        DeviceReading second = projector.Read();

        // Assert: a non-Ok sample does not overwrite the last good value.
        Assert.AreEqual(DeviceStatus.NoPower, second.Status);
        Assert.AreEqual(DeviceStatus.NoPower, projector.Status);
        Assert.AreEqual(80, projector.Brightness);
    }

    [TestMethod]
    public void SpeakerVolumeIsCappedAtMaxVolume()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,90,%,Ok");
        StereoSpeaker speaker = new(SpeakerPosition.Rear, path) { MaxVolume = 60 };

        // Act
        speaker.Read();

        // Assert
        Assert.AreEqual(60, speaker.Volume);
    }

    [TestMethod]
    public void LightsBrightnessStaysWithinMinimumAndMaximum()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,5,%,Ok",
            "2026-11-16T19:00:01,95,%,Ok"
        );
        Lights lights = new(path) { MinimumBrightness = 10, MaximumBrightness = 80 };

        // Act
        lights.Read();
        double low = lights.Brightness;
        lights.Read();
        double high = lights.Brightness;

        // Assert
        Assert.AreEqual(10, low);
        Assert.AreEqual(80, high);
    }

    [TestMethod]
    public void MotionSensorDecodesOccupiedSeats()
    {
        // Arrange: 5 is binary 101, so seats 1 and 3.
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,5,seats,Ok");
        MotionSensor sensor = new(path);

        // Act
        sensor.Read();

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 3 }, sensor.OccupiedSeats.ToList());
    }

    [TestMethod]
    public void BundledDataFilesAllLoad()
    {
        // Arrange: devices created with no path use the files in SCADAHMI Project/data.
        DataFileDevice[] devices =
        [
            new Lights(),
            new Projector(),
            new AirConditioner(),
            new MotionSensor(),
            new StereoSpeaker(SpeakerPosition.FrontLeft),
            new StereoSpeaker(SpeakerPosition.Center),
            new StereoSpeaker(SpeakerPosition.Surround),
            new StereoSpeaker(SpeakerPosition.Rear),
        ];

        foreach (DataFileDevice device in devices)
        {
            // Act: ten polls cover every line of each bundled file.
            for (int i = 0; i < 10; i++)
            {
                DeviceReading reading = device.Read();

                // Assert
                Assert.AreNotEqual(
                    DeviceStatus.Fault, reading.Status,
                    $"{device.DataFilePath}: {reading.Detail}"
                );
            }
        }
    }
}
