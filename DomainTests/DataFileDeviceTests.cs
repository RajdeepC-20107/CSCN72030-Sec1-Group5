namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for testing the foundations that data file
/// devices are built on.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class DataFileDeviceTests
{
    /// <summary>
    /// Polling a ten-line data file ten times should return one reading per
    /// poll in file order.
    /// </summary>
    [TestMethod]
    public void PolledTenTimesReturnsOneReadingPerPollInFileOrder()
    {
        // Arrange
        int expectedCount = 10;
        double[] expectedValues = [1.5, 2.5, 3.5, 4.5, 5.5, 6.5, 7.5, 8.5, 9.5, 10.5];
        DeviceStatus expectedStatus = DeviceStatus.Ok;
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(expectedCount));
        Lights lights = new(path);
        List<DeviceReading> readings = [];

        // Act
        for (int i = 0; i < expectedCount; i++)
        {
            readings.Add(lights.Read());
        }

        // Assert
        Assert.HasCount(expectedCount, readings);
        for (int i = 0; i < expectedCount; i++)
        {
            Assert.AreEqual(expectedValues[i], readings[i].Value);
            Assert.AreEqual(expectedStatus, readings[i].Status);
            Assert.AreEqual(lights.Guid, readings[i].DeviceGuid);
        }
    }

    /// <summary>
    /// Polling a data-file device past the end of its file should loop back and
    /// apply the first line to the device.
    /// </summary>
    [TestMethod]
    public void PolledPastTheEndAppliesTheFirstLineToTheDevice()
    {
        // Arrange
        int fileLength = 3;
        double expectedTemperature = 1.5;
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(fileLength));
        AirConditioner ac = new(path);

        for (int i = 0; i < fileLength; i++)
        {
            ac.Read();
        }

        // Act
        ac.Read();

        // Assert
        Assert.AreEqual(expectedTemperature, ac.Temperature);
    }

    /// <summary>
    /// Reading a device whose data file is missing should report a Fault
    /// without throwing.
    /// </summary>
    [TestMethod]
    public void MissingFileReportsFaultWithoutThrowing()
    {
        // Arrange
        DeviceStatus expectedStatus = DeviceStatus.Fault;
        Projector projector = new(DataFileTestHelper.NewPath());

        // Act
        DeviceReading reading = projector.Read(); //Used in asserts

        // Assert: the failure is reported as Fault instead of an exception.
        Assert.AreEqual(expectedStatus, reading.Status);
        Assert.AreEqual(expectedStatus, projector.Status);

        // Assert: the fault reading is stored and tied to the device.
        Assert.AreEqual(reading, projector.LastReading);
        Assert.AreEqual(projector.Guid, reading.DeviceGuid);
        Assert.IsNotNull(reading.Detail);
    }

    /// <summary>
    /// Reading a device whose data file is corrupt should report a Fault
    /// without throwing.
    /// </summary>
    [TestMethod]
    public void CorruptFileReportsFaultWithoutThrowing()
    {
        // Arrange
        DeviceStatus expectedStatus = DeviceStatus.Fault;
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,40.0,%,Ok",
            "garbage"
        );
        StereoSpeaker speaker = new(SpeakerPlacements.Center, path);

        // Act
        DeviceReading reading = speaker.Read();

        // Assert
        Assert.AreEqual(expectedStatus, reading.Status);
        Assert.AreEqual(expectedStatus, speaker.Status);
    }

    /// <summary>
    /// Reading a device again after its missing data file is created should
    /// clear the Fault.
    /// </summary>
    [TestMethod]
    public void FaultClearsOnceTheFileIsFixed()
    {
        // Arrange
        string path = DataFileTestHelper.NewPath();
        Lights lights = new(path);
        _ = lights.Read(); // Put the device into Fault before the file exists.
        File.WriteAllLines(path, ["2026-11-16T19:00:00,55,%,Ok"]);
        DeviceStatus expectedStatus = DeviceStatus.Ok;
        double expectedBrightness = 55;

        // Act
        DeviceReading reading = lights.Read();

        // Assert
        Assert.AreEqual(expectedStatus, reading.Status);
        Assert.AreEqual(expectedStatus, lights.Status);
        Assert.AreEqual(expectedBrightness, lights.Brightness);
    }

    /// <summary>
    /// Reading a line whose status is not Ok should pass that status through to
    /// the device.
    /// </summary>
    [TestMethod]
    public void StatusFromTheFileIsPassedThrough()
    {
        // Arrange
        DeviceStatus expectedStatus = DeviceStatus.NoPower;
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,80,%,Ok",
            "2026-11-16T19:00:01,0,%,NoPower"
        );
        Projector projector = new(path);
        projector.Read();

        // Act
        DeviceReading second = projector.Read();

        // Assert
        Assert.AreEqual(expectedStatus, second.Status);
        Assert.AreEqual(expectedStatus, projector.Status);
    }

    /// <summary>
    /// Reading a non-Ok sample after a good one should keep the last good
    /// value.
    /// </summary>
    [TestMethod]
    public void ANonOkSampleKeepsTheLastGoodValue()
    {
        // Arrange
        double expectedBrightness = 80;
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,80,%,Ok",
            "2026-11-16T19:00:01,0,%,NoPower"
        );
        Projector projector = new(path);
        projector.Read();

        // Act
        projector.Read();

        // Assert
        Assert.AreEqual(expectedBrightness, projector.Brightness);
    }

    /// <summary>
    /// Reading brightness samples outside the configured range should clamp
    /// the brightness to the minimum and maximum.
    /// </summary>
    [TestMethod]
    public void LightsBrightnessStaysWithinMinimumAndMaximum()
    {
        // Arrange
        ushort minimumBrightness = 10;
        ushort maximumBrightness = 80;
        double expectedLowBrightness = minimumBrightness;
        double expectedHighBrightness = maximumBrightness;
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,5,%,Ok",
            "2026-11-16T19:00:01,95,%,Ok"
        );
        Lights lights = new(path)
        {
            MinimumBrightness = minimumBrightness,
            MaximumBrightness = maximumBrightness,
        };

        // Act
        lights.Read();
        double low = lights.Brightness;
        lights.Read();
        double high = lights.Brightness;

        // Assert
        Assert.AreEqual(expectedLowBrightness, low);
        Assert.AreEqual(expectedHighBrightness, high);
    }

    /// <summary>
    /// Reading an occupancy mask should set the seats the sensor covers.
    /// </summary>
    [TestMethod]
    public void MotionSensorDecodesOccupiedSeats()
    {
        // Arrange: 5 is binary 101, so observed seats 1 and 3 are occupied.
        bool[] expectedOccupancy = [true, false, true, false];
        int[] expectedSeats = [1, 3];
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,5,seats,Ok");
        MotionSensor sensor = new(path);
        for (int i = 0; i < 4; i++) sensor.Observe(new Seat(new Position3D(i, 0, 0)));

        // Act
        sensor.Read();
        bool[] actualOccupancy = [.. sensor.Seats.Select(seat => seat.SeatedOn)];
        List<int> actualSeats = sensor.OccupiedSeatNumbers.ToList();

        // Assert
        CollectionAssert.AreEqual(expectedOccupancy, actualOccupancy);
        CollectionAssert.AreEqual(expectedSeats, actualSeats);
    }

    /// <summary>
    /// Reading an occupancy mask of zero should report no occupied seats.
    /// </summary>
    [TestMethod]
    public void MotionSensorEmptyMaskHasNoOccupiedSeats()
    {
        // Arrange
        int expectedSeatCount = 0;
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,seats,Ok");
        MotionSensor sensor = new(path);

        // Act
        sensor.Read();
        List<int> actualSeats = sensor.OccupiedSeatNumbers.ToList();

        // Assert
        Assert.HasCount(expectedSeatCount, actualSeats);
    }

    /// <summary>
    /// Reading every bundled data file should produce only non-Fault readings.
    /// </summary>
    [TestMethod]
    public void BundledDataFilesProduceNoFaultReadings()
    {
        // Arrange: devices created with no path use the files in SCADAHMI Project/data.
        int pollsPerFile = 10;
        DeviceStatus unexpectedStatus = DeviceStatus.Fault;
        DataFileDevice[] devices =
        [
            new Lights(),
            new Projector(),
            new AirConditioner(),
            new MotionSensor(),
            new StereoSpeaker(SpeakerPlacements.FrontLeft),
            new StereoSpeaker(SpeakerPlacements.Center),
            new StereoSpeaker(SpeakerPlacements.Surround),
            new StereoSpeaker(SpeakerPlacements.Rear),
        ];
        List<(DataFileDevice Device, DeviceReading Reading)> readings = [];

        // Act: ten polls cover every line of each bundled file.
        foreach (DataFileDevice device in devices)
        {
            for (int i = 0; i < pollsPerFile; i++)
            {
                readings.Add((device, device.Read()));
            }
        }

        // Assert
        foreach ((DataFileDevice device, DeviceReading reading) in readings)
        {
            Assert.AreNotEqual(
                unexpectedStatus, reading.Status,
                $"{device.DataFilePath}: {reading.Detail}"
            );
        }
    }
}
