namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class DevicePollerTests
{
    [TestMethod]
    public void DefaultIntervalReplaysTheDataFilesInRealTime()
    {
        // Arrange
        TimeSpan expected = TimeSpan.FromSeconds(1);

        // Act
        TimeSpan actual = DevicePoller.DefaultInterval;

        // Assert
        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void PollOnceReadsEveryDataFileDeviceOnce()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(0, 100, null, null, null, path), registry)!;
        AirConditioner ac = AirConditionerManager.CreateDevice(
            new CreateAirConditionerArgs(DataFilePath: path), registry)!;

        // Act
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);

        // Assert
        Assert.HasCount(2, readings);
        CollectionAssert.AreEquivalent(
            new[] { lights.Guid, ac.Guid },
            readings.Select(r => r.DeviceGuid).ToArray()
        );
        Assert.AreEqual(1.5, lights.Brightness);
        Assert.AreEqual(1.5, ac.Temperature);
    }

    [TestMethod]
    public void PollingTenTimesFollowsFileOrderThenLoops()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(10));
        DeviceRegistry registry = new();
        AirConditionerManager.CreateDevice(new CreateAirConditionerArgs(DataFilePath: path), registry);

        // Act
        List<double> values = [];
        for (int i = 0; i < 11; i++)
        {
            values.Add(DevicePoller.PollOnce(registry).Single().Value);
        }

        // Assert
        double[] expected = [1.5, 2.5, 3.5, 4.5, 5.5, 6.5, 7.5, 8.5, 9.5, 10.5, 1.5];
        CollectionAssert.AreEqual(expected, values);
    }

    [TestMethod]
    public void PollBumpsTheVersionWithoutRaisingACommand()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        ProjectorManager.CreateDevice(new CreateProjectorArgs(path), registry);
        int versionBefore = registry.Version;
        int changedRaised = 0;
        registry.Changed += (_, _) => changedRaised++;

        bool sawCommand = false;
        void Handler(object? sender, CommandExecutedEventArgs e)
        {
            if (ReferenceEquals(e.Registry, registry))
            {
                sawCommand = true;
            }
        }

        CommandBus.CommandExecuted += Handler;

        // Act
        try
        {
            DevicePoller.PollOnce(registry);
        }
        finally
        {
            CommandBus.CommandExecuted -= Handler;
        }

        // Assert
        Assert.IsFalse(sawCommand);
        Assert.AreEqual(versionBefore + 1, registry.Version);
        Assert.AreEqual(1, changedRaised);
    }

    [TestMethod]
    public void FaultedDeviceDoesNotStopTheOtherDevices()
    {
        // Arrange: the projector's file is missing, the others are fine.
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

        // Assert
        Assert.AreEqual(DeviceStatus.Fault, projector.Status);
        Assert.AreEqual(DeviceStatus.Fault, second.Single(r => r.DeviceGuid == projector.Guid).Status);

        // The healthy devices keep advancing through their files.
        Assert.AreEqual(DeviceStatus.Ok, lights.Status);
        Assert.AreEqual(DeviceStatus.Ok, ac.Status);
        Assert.AreEqual(2.5, second.Single(r => r.DeviceGuid == lights.Guid).Value);
        Assert.AreEqual(2.5, second.Single(r => r.DeviceGuid == ac.Guid).Value);
    }

    [TestMethod]
    public void DeviceThatThrowsIsReportedAsFault()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
        DeviceRegistry registry = new();
        ThrowingDevice throwing = new(path);
        registry.Subscribe(throwing);
        Lights lights = LightsManager.CreateDevice(
            new CreateLightsArgs(0, 100, null, null, null, path), registry)!;

        // Act
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(DeviceStatus.Fault, readings.Single(r => r.DeviceGuid == throwing.Guid).Status);
        Assert.AreEqual(DeviceStatus.Ok, readings.Single(r => r.DeviceGuid == lights.Guid).Status);
    }

    [TestMethod]
    public void DevicesWithoutADataFileAreNotPolled()
    {
        // Arrange
        DeviceRegistry registry = new();
        HelloDeviceManager.CreateDevice(new(), registry);
        int versionBefore = registry.Version;

        // Act
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);

        // Assert: nothing was read, so nothing changed.
        Assert.IsEmpty(readings);
        Assert.AreEqual(versionBefore, registry.Version);
    }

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

        // Act
        MotionSensorManager.RemoveDevice(sensor.Guid, registry);
        IReadOnlyList<DeviceReading> readings = DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(lights.Guid, readings.Single().DeviceGuid);
    }

    [TestMethod]
    public void StartPollsAtAFixedIntervalUntilStopped()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3));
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
        for (int i = 0; i < 4; i++)
        {
            Assert.IsTrue(arrived.Wait(TimeSpan.FromSeconds(5)), "No poll happened in time.");
        }

        poller.Stop();
        int countAfterStop;
        double[] firstFour;
        lock (received)
        {
            countAfterStop = received.Count;
            firstFour = received.Take(4).ToArray();
        }

        Thread.Sleep(100);

        // Assert
        CollectionAssert.AreEqual(new[] { 1.5, 2.5, 3.5, 1.5 }, firstFour);
        Assert.IsFalse(poller.IsRunning);
        lock (received)
        {
            Assert.HasCount(countAfterStop, received);
        }
    }

    [TestMethod]
    public void StartRejectsANonPositiveInterval()
    {
        // Arrange
        using DevicePoller poller = new(new DeviceRegistry());

        // Act + Assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => poller.Start(TimeSpan.Zero));
    }

    /// <summary>
    /// A badly behaved device that breaks the "Read never throws" rule:
    /// its file loads fine, but handling the sample throws.
    /// </summary>
    private sealed class ThrowingDevice(string path) : DataFileDevice(path)
    {
        public override string Name { get; set; } = nameof(ThrowingDevice);

        protected override void OnSample(DeviceReading reading) =>
            throw new InvalidOperationException("sensor exploded");
    }
}
