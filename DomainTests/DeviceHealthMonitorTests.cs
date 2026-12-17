namespace UnitTests;

using SCADAHMI_Project;

[TestCategory("Integration")]
[TestClass]
public sealed class DeviceHealthMonitorTests
{
    [TestMethod]
    public void StopsShowWhenHalfOfDataFileDevicesAreUnhealthy()
    {
        DeviceRegistry registry = new();
        ShowState show = new();
        show.Start();

        // 2 unhealthy / 4 total = 50%
        LightsManager.CreateDevice(new CreateLightsArgs(0,100,null,null,null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,Disconnected")), registry);
        ProjectorManager.CreateDevice(new CreateProjectorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,NoPower")), registry);
        AirConditionerManager.CreateDevice(new CreateAirConditionerArgs(null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,20,C,Ok")), registry);
        MotionSensorManager.CreateDevice(new CreateMotionSensorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,seats,Ok")), registry);

        DevicePoller.PollOnce(registry);
        bool stopped = DeviceHealthMonitor.StopShowIfMajorityUnhealthy(registry, show);

        Assert.IsTrue(stopped);
        Assert.IsFalse(show.Playing);
    }

    [TestMethod]
    public void DoesNotStopShowBelowHalf()
    {
        DeviceRegistry registry = new();
        ShowState show = new();
        show.Start();

        LightsManager.CreateDevice(new CreateLightsArgs(0,100,null,null,null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,Disconnected")), registry); // unhealthy
        ProjectorManager.CreateDevice(new CreateProjectorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,1,%,Ok")), registry);
        AirConditionerManager.CreateDevice(new CreateAirConditionerArgs(null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,20,C,Ok")), registry);
        MotionSensorManager.CreateDevice(new CreateMotionSensorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,seats,Ok")), registry);

        DevicePoller.PollOnce(registry);
        bool stopped = DeviceHealthMonitor.StopShowIfMajorityUnhealthy(registry, show);

        Assert.IsFalse(stopped);
        Assert.IsTrue(show.Playing);
    }

    [TestMethod]
    public void DoesNothingWhenShowNotPlaying()
    {
        DeviceRegistry registry = new();
        ShowState show = new();

        LightsManager.CreateDevice(new CreateLightsArgs(0,100,null,null,null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,Fault")), registry);
        ProjectorManager.CreateDevice(new CreateProjectorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,Fault")), registry);

        DevicePoller.PollOnce(registry);
        bool stopped = DeviceHealthMonitor.StopShowIfMajorityUnhealthy(registry, show);

        Assert.IsFalse(stopped);
        Assert.IsFalse(show.Playing);
    }

    [TestMethod]
    public void IgnoresNonDataFileDevicesInDenominator()
    {
        DeviceRegistry registry = new();
        ShowState show = new();
        show.Start();

        // 1/2 data-file devices unhealthy => 50% should stop, even if many non-data-file devices exist.
        HelloDeviceManager.CreateDevice(new CreateHelloDeviceArgs("hi"), registry);
        LightsManager.CreateDevice(new CreateLightsArgs(0,100,null,null,null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,Disconnected")), registry);
        ProjectorManager.CreateDevice(new CreateProjectorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,1,%,Ok")), registry);

        DevicePoller.PollOnce(registry);
        bool stopped = DeviceHealthMonitor.StopShowIfMajorityUnhealthy(registry, show);

        Assert.IsTrue(stopped);
        Assert.IsFalse(show.Playing);
    }

    [TestMethod]
    public void StopsShowWhenMajorityAlreadyUnhealthyAtShowStart()
    {
        DeviceRegistry registry = new();
        ShowState show = new();

        LightsManager.CreateDevice(new CreateLightsArgs(0,100,null,null,null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,Fault")), registry);
        ProjectorManager.CreateDevice(new CreateProjectorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,%,NoPower")), registry);
        AirConditionerManager.CreateDevice(new CreateAirConditionerArgs(null,
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,20,C,Ok")), registry);
        MotionSensorManager.CreateDevice(new CreateMotionSensorArgs(
            DataFileTestHelper.WriteFile("2026-11-16T19:00:00,0,seats,Ok")), registry);

        DevicePoller.PollOnce(registry); // statuses become unhealthy before show starts
        show.Started += (_, _) => DeviceHealthMonitor.StopShowIfMajorityUnhealthy(registry, show);
        show.Start();

        Assert.IsFalse(show.Playing);
    }
}

