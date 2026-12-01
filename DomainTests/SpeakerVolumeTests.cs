namespace UnitTests;

using SCADAHMI_Project;

[TestClass]
public sealed class SpeakerVolumeTests
{
    private static StereoSpeaker NewSpeaker(
        DeviceRegistry registry,
        SpeakerPosition position = SpeakerPosition.FrontLeft,
        double? maxVolume = null,
        string? path = null) =>
        StereoSpeakerManager.CreateDevice(
            new CreateStereoSpeakerArgs(
                position, maxVolume, path ?? DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;

    [TestMethod]
    public void SetMaxVolumeChangesTheMaximumAndBumpsTheVersion()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        int before = registry.Version;

        StereoSpeakerManager.SetMaxVolume([(speaker, 60)], registry);

        Assert.AreEqual(60, speaker.MaxVolume);
        Assert.AreEqual(before + 1, registry.Version);
    }

    [TestMethod]
    public void SetMaxVolumeToTheSameValueKeepsTheVersion()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: 60);
        int before = registry.Version;

        StereoSpeakerManager.SetMaxVolume([(speaker, 60)], registry);

        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void SetMaxVolumeOutsideZeroToOneHundredIsClamped()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);

        StereoSpeakerManager.SetMaxVolume([(speaker, 150)], registry);
        Assert.AreEqual(100, speaker.MaxVolume);

        StereoSpeakerManager.SetMaxVolume([(speaker, -5)], registry);
        Assert.AreEqual(0, speaker.MaxVolume);
    }

    [TestMethod]
    public void LoweringTheMaximumTurnsALouderSpeakerDownToIt()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        speaker.Volume = 80;

        StereoSpeakerManager.SetMaxVolume([(speaker, 50)], registry);

        Assert.AreEqual(50, speaker.Volume);
        Assert.AreEqual(50, speaker.MaxVolume);
    }

    [TestMethod]
    public void RaisingTheMaximumLeavesTheVolumeAlone()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: 50);
        speaker.Volume = 40;

        StereoSpeakerManager.SetMaxVolume([(speaker, 90)], registry);

        Assert.AreEqual(40, speaker.Volume);
    }

    [TestMethod]
    public void SetVolumeAboveTheMaximumIsHeldAtTheMaximum()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: 60);

        StereoSpeakerManager.SetVolume([(speaker, 90)], registry);

        Assert.AreEqual(60, speaker.Volume);
    }

    [TestMethod]
    public void SetVolumeBelowTheMaximumIsKept()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: 60);

        StereoSpeakerManager.SetVolume([(speaker, 40)], registry);

        Assert.AreEqual(40, speaker.Volume);
    }

    [TestMethod]
    public void SetVolumeBelowZeroIsHeldAtZero()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        speaker.Volume = 30;

        StereoSpeakerManager.SetVolume([(speaker, -10)], registry);

        Assert.AreEqual(0, speaker.Volume);
    }

    [TestMethod]
    public void SetVolumeToTheCurrentValueKeepsTheVersion()
    {
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        speaker.Volume = 40;
        int before = registry.Version;

        StereoSpeakerManager.SetVolume([(speaker, 40)], registry);

        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void CommandsOnlyChangeTheSpeakersInTheList()
    {
        DeviceRegistry registry = new();
        StereoSpeaker left = NewSpeaker(registry, SpeakerPosition.FrontLeft);
        StereoSpeaker rear = NewSpeaker(registry, SpeakerPosition.Rear);

        StereoSpeakerManager.SetMaxVolume([(left, 60)], registry);

        Assert.AreEqual(60, left.MaxVolume);
        Assert.AreEqual(100, rear.MaxVolume);
    }

    [TestMethod]
    public void CommandsIgnoreSpeakersThatAreNotSubscribed()
    {
        DeviceRegistry registry = new();
        StereoSpeaker stranger = new();
        int before = registry.Version;

        StereoSpeakerManager.SetMaxVolume([(stranger, 10)], registry);
        StereoSpeakerManager.SetVolume([(stranger, 10)], registry);

        Assert.AreEqual(100, stranger.MaxVolume);
        Assert.AreEqual(0, stranger.Volume);
        Assert.AreEqual(before, registry.Version);
    }

    [TestMethod]
    public void AReadingLouderThanTheMaximumIsHeldAtTheMaximum()
    {
        DeviceRegistry registry = new();
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:01,90.0,%,Ok");
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: 60, path: path);

        DevicePoller.PollOnce(registry);

        Assert.AreEqual(60, speaker.Volume);
    }

    [TestMethod]
    public void ChangingTheMaximumShowsUpInTheNextReading()
    {
        DeviceRegistry registry = new();
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:01,90.0,%,Ok");
        StereoSpeaker speaker = NewSpeaker(registry, path: path);
        DevicePoller.PollOnce(registry);
        Assert.AreEqual(90, speaker.Volume);

        StereoSpeakerManager.SetMaxVolume([(speaker, 70)], registry);
        DevicePoller.PollOnce(registry);

        Assert.AreEqual(70, speaker.MaxVolume);
        Assert.AreEqual(70, speaker.Volume);
    }
}
