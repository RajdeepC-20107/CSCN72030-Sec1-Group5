namespace UnitTests;

using SCADAHMI_Project;

[TestCategory("Integration")]
[TestClass]
public sealed class InterruptHandlerTests
{
    private const string Mom = "5195550199";

    private static string FileWithStatus(string status) =>
        DataFileTestHelper.WriteFile($"2026-11-16T19:00:01,0.0,%,{status}");

    /// <summary>
    /// Subscribes a device that reports the given status and polls it once.
    /// </summary>
    private static void AddDevice(DeviceRegistry registry, string status, int kind)
    {
        string path = FileWithStatus(status);

        switch (kind)
        {
            case 0:
                AirConditionerManager.CreateDevice(new CreateAirConditionerArgs(DataFilePath: path), registry);
                break;
            case 1:
                ProjectorManager.CreateDevice(new CreateProjectorArgs(path), registry);
                break;
            default:
                StereoSpeakerManager.CreateDevice(
                    new CreateStereoSpeakerArgs(SpeakerPlacements.FrontLeft, DataFilePath: path), registry);
                break;
        }

        DevicePoller.PollOnce(registry);
    }

    private static InterruptHandler HandlerWithMom()
    {
        InterruptHandler handler = new();
        handler.AddNumber(Mom);
        return handler;
    }

    [TestMethod]
    public void NothingInterruptsWhenEverythingIsHealthy()
    {
        DeviceRegistry registry = new();
        AddDevice(registry, "Ok", 0);

        InterruptState state = new InterruptHandler().Evaluate(registry);

        Assert.IsFalse(state.Interrupted);
        Assert.IsEmpty(state.Faults);
    }

    [TestMethod]
    public void ImportantCallInterruptsAndNamesTheCaller()
    {
        InterruptHandler handler = HandlerWithMom();

        bool interrupts = handler.ReceiveCall("(519) 555-0199");
        InterruptState state = handler.Evaluate(new DeviceRegistry());

        Assert.IsTrue(interrupts);
        Assert.IsTrue(state.Interrupted);
        Assert.IsTrue(state.CallInterrupts);
        Assert.AreEqual(Mom, state.ActiveCaller);
    }

    [TestMethod]
    public void UnlistedCallerIsIgnored()
    {
        InterruptHandler handler = HandlerWithMom();

        bool interrupts = handler.ReceiveCall("2125550100");

        Assert.IsFalse(interrupts);
        Assert.IsFalse(handler.Evaluate(new DeviceRegistry()).Interrupted);
    }

    [TestMethod]
    public void NoInterruptIgnoresAnImportantCall()
    {
        InterruptHandler handler = HandlerWithMom();
        handler.SetNoInterrupt(true);

        bool interrupts = handler.ReceiveCall(Mom);

        Assert.IsFalse(interrupts);
        Assert.IsFalse(handler.Evaluate(new DeviceRegistry()).Interrupted);
    }

    [TestMethod]
    public void TurningCallRuleOffIgnoresAnImportantCall()
    {
        InterruptHandler handler = HandlerWithMom();
        handler.SetCallRule(false);

        Assert.IsFalse(handler.ReceiveCall(Mom));
    }

    [TestMethod]
    public void NoInterruptEndsAnActiveCallInterruption()
    {
        InterruptHandler handler = HandlerWithMom();
        handler.ReceiveCall(Mom);

        handler.SetNoInterrupt(true);

        Assert.IsFalse(handler.Evaluate(new DeviceRegistry()).Interrupted);
    }

    [TestMethod]
    public void EndingTheCallResumesPlayback()
    {
        InterruptHandler handler = HandlerWithMom();
        handler.ReceiveCall(Mom);

        handler.EndCall();

        InterruptState state = handler.Evaluate(new DeviceRegistry());
        Assert.IsFalse(state.Interrupted);
        Assert.IsNull(state.ActiveCaller);
    }

    [TestMethod]
    public void OneFaultStaysBelowTheDefaultThreshold()
    {
        DeviceRegistry registry = new();
        AddDevice(registry, "Fault", 0);
        AddDevice(registry, "Ok", 1);

        InterruptState state = new InterruptHandler().Evaluate(registry);

        Assert.HasCount(1, state.Faults);
        Assert.IsFalse(state.FaultsInterrupt);
        Assert.IsFalse(state.Interrupted);
    }

    [TestMethod]
    public void TwoUnhealthyDevicesReachTheThresholdAndAreNamed()
    {
        DeviceRegistry registry = new();
        AddDevice(registry, "NoPower", 1);
        AddDevice(registry, "Disconnected", 2);
        AddDevice(registry, "Ok", 0);

        InterruptState state = new InterruptHandler().Evaluate(registry);

        Assert.IsTrue(state.Interrupted);
        Assert.IsTrue(state.FaultsInterrupt);
        Assert.IsFalse(state.CallInterrupts);
        Assert.HasCount(2, state.Faults);
        CollectionAssert.AreEquivalent(
            new[] { DeviceStatus.NoPower, DeviceStatus.Disconnected },
            state.Faults.Select(f => f.Status).ToArray()
        );
    }

    [TestMethod]
    public void NoInterruptDoesNotSilenceFaults()
    {
        DeviceRegistry registry = new();
        AddDevice(registry, "Fault", 0);
        AddDevice(registry, "Fault", 1);
        InterruptHandler handler = new();

        handler.SetNoInterrupt(true);

        Assert.IsTrue(handler.Evaluate(registry).Interrupted);
    }

    [TestMethod]
    public void LoweringTheThresholdToOneMakesOneFaultInterrupt()
    {
        DeviceRegistry registry = new();
        AddDevice(registry, "Fault", 0);
        InterruptHandler handler = new();

        Assert.IsTrue(handler.SetFaultThreshold(1));

        Assert.IsTrue(handler.Evaluate(registry).Interrupted);
    }

    [TestMethod]
    public void FaultThresholdOutsideOneToTenIsRejected()
    {
        InterruptHandler handler = new();

        Assert.IsFalse(handler.SetFaultThreshold(0));
        Assert.IsFalse(handler.SetFaultThreshold(11));
        Assert.AreEqual(
            InterruptHandler.DefaultFaultThreshold,
            handler.Evaluate(new DeviceRegistry()).FaultThreshold
        );
    }

    [TestMethod]
    public void AddNumberNormalizesRejectsBadNumbersAndDuplicates()
    {
        InterruptHandler handler = new();

        Assert.AreEqual(AddNumberResult.Added, handler.AddNumber("519-555-0199"));
        Assert.AreEqual(AddNumberResult.Duplicate, handler.AddNumber("(519) 555 0199"));
        Assert.AreEqual(AddNumberResult.Invalid, handler.AddNumber("12345"));
        Assert.AreEqual(AddNumberResult.Invalid, handler.AddNumber("1234567890123456"));
        CollectionAssert.AreEqual(new[] { Mom }, handler.ImportantNumbers.ToArray());
    }

    [TestMethod]
    public void RemovedNumberNoLongerInterrupts()
    {
        InterruptHandler handler = HandlerWithMom();

        Assert.IsTrue(handler.RemoveNumber("519 555 0199"));
        Assert.IsFalse(handler.RemoveNumber(Mom));
        Assert.IsFalse(handler.ReceiveCall(Mom));
    }

    [TestMethod]
    public void SettingsChangedFiresOnlyWhenSomethingChanged()
    {
        InterruptHandler handler = new();
        int raised = 0;
        handler.SettingsChanged += (_, _) => raised++;

        handler.AddNumber(Mom);          // changed
        handler.AddNumber(Mom);          // duplicate, no change
        handler.EndCall();               // no call, no change
        handler.SetNoInterrupt(true);    // changed

        Assert.AreEqual(2, raised);
    }

    [TestMethod]
    public void ImportantCallEndsAPlayingShow()
    {
        // Arrange
        ShowState show = new();
        InterruptHandler handler = new(show);
        handler.AddNumber(Mom);
        show.Start();

        // Act
        bool interrupts = handler.ReceiveCall(Mom);

        // Assert
        Assert.IsTrue(interrupts);
        Assert.IsFalse(show.Playing);
    }

    [TestMethod]
    public void CallFromAnUnknownNumberLeavesTheShowPlaying()
    {
        // Arrange
        ShowState show = new();
        InterruptHandler handler = new(show);
        handler.AddNumber(Mom);
        show.Start();

        // Act
        bool interrupts = handler.ReceiveCall("5195550100");

        // Assert
        Assert.IsFalse(interrupts);
        Assert.IsTrue(show.Playing);
    }

    [TestMethod]
    public void NoInterruptModeLeavesTheShowPlayingDuringAnImportantCall()
    {
        // Arrange
        ShowState show = new();
        InterruptHandler handler = new(show);
        handler.AddNumber(Mom);
        handler.SetNoInterrupt(true);
        show.Start();

        // Act
        bool interrupts = handler.ReceiveCall(Mom);

        // Assert
        Assert.IsFalse(interrupts);
        Assert.IsTrue(show.Playing);
    }

    [TestMethod]
    public void EndingTheCallDoesNotRestartTheShow()
    {
        // Arrange
        ShowState show = new();
        InterruptHandler handler = new(show);
        handler.AddNumber(Mom);
        show.Start();
        handler.ReceiveCall(Mom);

        // Act
        handler.EndCall();

        // Assert
        Assert.IsFalse(show.Playing);
    }
}
