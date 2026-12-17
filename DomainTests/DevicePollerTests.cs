namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for the device poller, used for data file devices.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class DevicePollerTests
{
    /// <summary>
    /// Polling a registry once with two data-file devices should return one
    /// reading per device.
    /// </summary>
    [TestMethod]
    public void PollOnceReturnsOneReadingPerDevice()
    {
        // Arrange
        double expectedValue = 1.5;
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(0, 100, null, null, null, path), registry)!;
        AirConditioner ac = AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(DataFilePath: path), registry)!;
        Guid[] expectedGuids = [lights.Guid, ac.Guid];

        // Act
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);

        // Assert
        Assert.HasCount(expectedGuids.Length, readings);
        CollectionAssert.AreEquivalent(
            expectedGuids,
            readings.Select(r => r.DeviceGuid).ToArray()
        );
        Assert.AreEqual(expectedValue, readings.Single(r => r.DeviceGuid == lights.Guid).Value);
        Assert.AreEqual(expectedValue, readings.Single(r => r.DeviceGuid == ac.Guid).Value);
    }

    /// <summary>
    /// Polling a ten-line data file repeatedly should follow file order and
    /// then loop back to the first line.
    /// </summary>
    [TestMethod]
    public void PollingTenTimesFollowsFileOrderThenLoops()
    {
        // Arrange
        int lineCount = 10;
        double[] expectedValues =
        [
            1.5, 2.5, 3.5, 4.5, 5.5, 6.5, 7.5, 8.5, 9.5, 10.5, 1.5,
        ];
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(lineCount));
        DeviceRegistry registry = new();
        AirConditionerManager.CreateDevice(new CreateAirConditionerArgs(DataFilePath: path), registry);
        List<double> values = [];

        // Act
        for (int i = 0; i < expectedValues.Length; i++)
        {
            values.Add(DevicePoller.PollOnce(registry).Single().Value);
        }

        // Assert
        CollectionAssert.AreEqual(expectedValues, values);
    }

    /// <summary>
    /// Polling a registry should bump the version without raising a command.
    /// </summary>
    [TestMethod]
    public void PollBumpsTheVersionWithoutRaisingACommand()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        ProjectorManager.CreateDevice(new CreateProjectorArgs(path), registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;
        int expectedChangedCount = 1;
        int changedRaised = 0;
        registry.Changed += (_, _) => changedRaised++;

        bool sawCommand = false;

        /// <summary>
        /// Records when a command is executed against this registry.
        /// </summary>
        void Handler(object? sender, CommandExecutedEventArgs e)
        {
            if (ReferenceEquals(e.Registry, registry))
            {
                sawCommand = true;
            }
        }

        CommandBus bus = CommandBus.Instance;
        bus.CommandExecuted += Handler;

        // Act
        try
        {
            DevicePoller.PollOnce(registry);
        }
        finally
        {
            bus.CommandExecuted -= Handler;
        }

        // Assert
        Assert.IsFalse(sawCommand);
        Assert.AreEqual(expectedVersion, registry.Version);
        Assert.AreEqual(expectedChangedCount, changedRaised);
    }

    /// <summary>
    /// Polling a registry where one device's file is missing should not stop
    /// the other devices.
    /// </summary>
    [TestMethod]
    public void MissingFileDeviceDoesNotStopTheOtherDevices()
    {
        // Arrange: the projector's file is missing, the others are fine.
        double expectedValue = 2.5;
        DeviceStatus expectedFault = DeviceStatus.Fault;
        DeviceStatus expectedOk = DeviceStatus.Ok;
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(0, 100, null, null, null, path), registry)!;
        Projector projector = ProjectorManager.CreateDevice(
            new CreateProjectorArgs(DataFileTestHelper.NewPath()), registry)!;
        AirConditioner ac = AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(DataFilePath: path), registry)!;

        // Act
        DevicePoller.PollOnce(registry);
        IReadOnlyList<DeviceReading> second = DevicePoller.PollOnce(registry);
        DeviceReading projectorReading = second.Single(r => r.DeviceGuid == projector.Guid);
        DeviceReading lightsReading = second.Single(r => r.DeviceGuid == lights.Guid);
        DeviceReading airConditionerReading = second.Single(r => r.DeviceGuid == ac.Guid);

        // Assert: the missing file is reported as Fault.
        Assert.AreEqual(expectedFault, projectorReading.Status);

        // Assert: the healthy devices keep advancing through their files.
        Assert.AreEqual(expectedOk, lightsReading.Status);
        Assert.AreEqual(expectedOk, airConditionerReading.Status);
        Assert.AreEqual(expectedValue, lightsReading.Value);
        Assert.AreEqual(expectedValue, airConditionerReading.Value);
    }

    /// <summary>
    /// Polling a device whose sample handling throws should report that device
    /// as Fault and leave the other devices Ok.
    /// </summary>
    [TestMethod]
    public void DeviceThatThrowsIsReportedAsFault()
    {
        // Arrange
        DeviceStatus expectedFault = DeviceStatus.Fault;
        DeviceStatus expectedOk = DeviceStatus.Ok;
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        ThrowingDevice throwing = new(path);
        registry.Subscribe(throwing);
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(0, 100, null, null, null, path), registry)!;

        // Act
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);
        DeviceReading throwingReading = readings.Single(r => r.DeviceGuid == throwing.Guid);
        DeviceReading lightsReading = readings.Single(r => r.DeviceGuid == lights.Guid);

        // Assert
        Assert.AreEqual(expectedFault, throwingReading.Status);
        Assert.AreEqual(expectedOk, lightsReading.Status);
    }

    /// <summary>
    /// Polling a registry with no data-file devices should read nothing and
    /// change nothing.
    /// </summary>
    [TestMethod]
    public void DevicesWithoutADataFileAreNotPolled()
    {
        // Arrange
        DeviceRegistry registry = new();
        HelloDeviceManager.CreateDevice(new(), registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);

        // Assert: nothing was read, so nothing changed.
        Assert.IsEmpty(readings);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Polling a registry after a device is removed should read only the
    /// remaining devices.
    /// </summary>
    [TestMethod]
    public void RemovedDeviceIsNoLongerPolled()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(0, 100, null, null, null, path), registry)!;
        MotionSensor sensor = MotionSensorManager.CreateDevice(
            new CreateMotionSensorArgs(path), registry)!;
        Guid expectedGuid = lights.Guid;

        // Act
        MotionSensorManager.RemoveDevice(sensor.Guid, registry);
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(expectedGuid, readings.Single().DeviceGuid);
    }

    /// <summary>
    /// Starting the poller with a positive interval should poll repeatedly
    /// until it is stopped.
    /// </summary>
    [TestMethod]
    public void StartPollsRepeatedlyUntilStopped()
    {
        // Arrange
        int lineCount = 3;
        double[] expectedFirstFour = [1.5, 2.5, 3.5, 1.5];
        bool[] expectedArrivals = [true, true, true, true];
        int pollsToWaitFor = expectedArrivals.Length;
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(lineCount));
        DeviceRegistry registry = new();
        LightsManager.CreateDevice(new CreateLightsArgs(0, 100, null, null, null, path), registry);
        using DevicePoller poller = new(registry);

        List<double> received = [];
        using SemaphoreSlim arrived = new(0);
        poller.Polled += (_, readings) =>
        {
            lock (received)
            {
                received.AddRange(readings.Select(r => r.Value));
            }

            arrived.Release();
        };

        // Act: wait for four polls, which wraps the three-line file once.
        poller.Start(TimeSpan.FromMilliseconds(20));
        bool[] arrivals = new bool[pollsToWaitFor];
        for (int i = 0; i < pollsToWaitFor; i++)
        {
            arrivals[i] = arrived.Wait(TimeSpan.FromSeconds(5));
        }

        poller.Stop();
        int countAfterStop;
        double[] firstFour;
        lock (received)
        {
            countAfterStop = received.Count;
            firstFour = received.Take(expectedFirstFour.Length).ToArray();
        }

        Thread.Sleep(100);
        int countAfterWaiting;
        lock (received)
        {
            countAfterWaiting = received.Count;
        }

        // Assert
        CollectionAssert.AreEqual(expectedArrivals, arrivals);
        CollectionAssert.AreEqual(expectedFirstFour, firstFour);
        Assert.IsFalse(poller.IsRunning);
        Assert.AreEqual(countAfterStop, countAfterWaiting);
    }

    /// <summary>
    /// Starting the poller with a non-positive interval should throw an
    /// ArgumentOutOfRangeException.
    /// </summary>
    [TestMethod]
    public void StartRejectsANonPositiveInterval()
    {
        // Arrange
        using DevicePoller poller = new(new DeviceRegistry());
        TimeSpan invalidInterval = TimeSpan.Zero;

        // Act
        Action start = () => poller.Start(invalidInterval);

        // Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(start);
    }

    /// <summary>
    /// A badly behaved device that breaks the "Read never throws" rule:
    /// its file loads fine, but handling the sample throws.
    /// </summary>
    private sealed class ThrowingDevice(string path) : DataFileDevice(path)
    {
        /// <summary>
        /// Gets or sets the name of the throwing device.
        /// </summary>
        public override string Name { get; set; } = nameof(ThrowingDevice);

        /// <summary>
        /// Throws so the poller has to turn the failure into a Fault reading.
        /// </summary>
        protected override void OnSample(DeviceReading reading) =>
            throw new InvalidOperationException("sensor exploded");
    }
}
