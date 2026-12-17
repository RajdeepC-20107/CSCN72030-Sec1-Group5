namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for manipulating stereo speaker objects.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class StereoSpeakerTests
{
    /// <summary>
    /// Creates a speaker subscribed to the registry, optionally with a
    /// position, maximum volume, and data file.
    /// </summary>
    private static StereoSpeaker NewSpeaker(
        DeviceRegistry registry,
        SpeakerPlacement? placement = null,
        double? maxVolume = null,
        string? path = null) =>
        StereoSpeakerManager.CreateDevice(
            new CreateStereoSpeakerArgs(
                placement ?? SpeakerPlacements.FrontLeft, maxVolume, path ?? DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;

    /// <summary>
    /// Setting a new maximum volume should change the maximum and bump the
    /// version.
    /// </summary>
    [TestMethod]
    public void SetMaxVolumeChangesTheMaximumAndBumpsTheVersion()
    {
        // Arrange
        double expectedMaxVolume = 60;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore + 1;

        // Act
        StereoSpeakerManager.SetMaxVolume([(speaker, expectedMaxVolume)], registry);

        // Assert
        Assert.AreEqual(expectedMaxVolume, speaker.MaxVolume);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting the maximum volume to its current value should keep the
    /// version.
    /// </summary>
    [TestMethod]
    public void SetMaxVolumeToTheSameValueKeepsTheVersion()
    {
        // Arrange
        double maxVolume = 60;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: maxVolume);
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        StereoSpeakerManager.SetMaxVolume([(speaker, maxVolume)], registry);

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting a maximum volume outside zero to one hundred should clamp it to
    /// the nearest bound.
    /// </summary>
    [TestMethod]
    public void SetMaxVolumeOutsideZeroToOneHundredIsClamped()
    {
        // Arrange
        double expectedMaximum = 100;
        double expectedMinimum = 0;
        double aboveMaximum = 150;
        double belowMinimum = -5;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);

        // Act
        StereoSpeakerManager.SetMaxVolume([(speaker, aboveMaximum)], registry);
        double maxAfterHigh = speaker.MaxVolume;
        StereoSpeakerManager.SetMaxVolume([(speaker, belowMinimum)], registry);
        double maxAfterLow = speaker.MaxVolume;

        // Assert
        Assert.AreEqual(expectedMaximum, maxAfterHigh);
        Assert.AreEqual(expectedMinimum, maxAfterLow);
    }

    /// <summary>
    /// Lowering the maximum volume below the current volume should turn the
    /// speaker down to the new maximum.
    /// </summary>
    [TestMethod]
    public void LoweringTheMaximumTurnsALouderSpeakerDownToIt()
    {
        // Arrange
        double volume = 80;
        double newMaxVolume = 50;
        double expectedVolume = newMaxVolume;
        double expectedMaxVolume = newMaxVolume;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        speaker.Volume = volume;

        // Act
        StereoSpeakerManager.SetMaxVolume([(speaker, newMaxVolume)], registry);

        // Assert
        Assert.AreEqual(expectedVolume, speaker.Volume);
        Assert.AreEqual(expectedMaxVolume, speaker.MaxVolume);
    }

    /// <summary>
    /// Raising the maximum volume should leave the current volume alone.
    /// </summary>
    [TestMethod]
    public void RaisingTheMaximumLeavesTheVolumeAlone()
    {
        // Arrange
        double maxVolume = 50;
        double volume = 40;
        double newMaxVolume = 90;
        double expectedVolume = volume;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: maxVolume);
        speaker.Volume = volume;

        // Act
        StereoSpeakerManager.SetMaxVolume([(speaker, newMaxVolume)], registry);

        // Assert
        Assert.AreEqual(expectedVolume, speaker.Volume);
    }

    /// <summary>
    /// Setting a volume above the maximum should hold it at the maximum.
    /// </summary>
    [TestMethod]
    public void SetVolumeAboveTheMaximumIsHeldAtTheMaximum()
    {
        // Arrange
        double maxVolume = 60;
        double requestedVolume = 90;
        double expectedVolume = maxVolume;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: maxVolume);

        // Act
        StereoSpeakerManager.SetVolume([(speaker, requestedVolume)], registry);

        // Assert
        Assert.AreEqual(expectedVolume, speaker.Volume);
    }

    /// <summary>
    /// Setting a volume below the maximum should keep the requested value.
    /// </summary>
    [TestMethod]
    public void SetVolumeBelowTheMaximumIsKept()
    {
        // Arrange
        double maxVolume = 60;
        double expectedVolume = 40;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: maxVolume);

        // Act
        StereoSpeakerManager.SetVolume([(speaker, expectedVolume)], registry);

        // Assert
        Assert.AreEqual(expectedVolume, speaker.Volume);
    }

    /// <summary>
    /// Setting a volume below zero should hold it at zero.
    /// </summary>
    [TestMethod]
    public void SetVolumeBelowZeroIsHeldAtZero()
    {
        // Arrange
        double initialVolume = 30;
        double requestedVolume = -10;
        double expectedVolume = 0;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        speaker.Volume = initialVolume;

        // Act
        StereoSpeakerManager.SetVolume([(speaker, requestedVolume)], registry);

        // Assert
        Assert.AreEqual(expectedVolume, speaker.Volume);
    }

    /// <summary>
    /// Setting the volume to its current value should keep the version.
    /// </summary>
    [TestMethod]
    public void SetVolumeToTheCurrentValueKeepsTheVersion()
    {
        // Arrange
        double volume = 40;
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        speaker.Volume = volume;
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        StereoSpeakerManager.SetVolume([(speaker, volume)], registry);

        // Assert
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Setting a maximum volume for one speaker should leave the other
    /// speakers unchanged.
    /// </summary>
    [TestMethod]
    public void CommandsOnlyChangeTheSpeakersInTheList()
    {
        // Arrange
        double newMaxVolume = 60;
        double expectedChangedMaxVolume = newMaxVolume;
        double expectedUntouchedMaxVolume = 100;
        DeviceRegistry registry = new();
        StereoSpeaker left = NewSpeaker(registry, SpeakerPlacements.FrontLeft);
        StereoSpeaker rear = NewSpeaker(registry, SpeakerPlacements.Rear);

        // Act
        StereoSpeakerManager.SetMaxVolume([(left, newMaxVolume)], registry);

        // Assert
        Assert.AreEqual(expectedChangedMaxVolume, left.MaxVolume);
        Assert.AreEqual(expectedUntouchedMaxVolume, rear.MaxVolume);
    }

    /// <summary>
    /// Setting volume where the speaker is not subscribed should leave the
    /// speaker unchanged and keep the version.
    /// </summary>
    [TestMethod]
    public void CommandsIgnoreSpeakersThatAreNotSubscribed()
    {
        // Arrange
        double newMaxVolume = 10;
        double newVolume = 10;
        double expectedMaxVolume = 100;
        double expectedVolume = 0;
        DeviceRegistry registry = new();
        StereoSpeaker stranger = new();
        int versionBefore = registry.Version;
        int expectedVersion = versionBefore;

        // Act
        StereoSpeakerManager.SetMaxVolume([(stranger, newMaxVolume)], registry);
        StereoSpeakerManager.SetVolume([(stranger, newVolume)], registry);

        // Assert
        Assert.AreEqual(expectedMaxVolume, stranger.MaxVolume);
        Assert.AreEqual(expectedVolume, stranger.Volume);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// Polling a reading louder than the maximum should hold the speaker at
    /// the maximum.
    /// </summary>
    [TestMethod]
    public void AReadingLouderThanTheMaximumIsHeldAtTheMaximum()
    {
        // Arrange
        double maxVolume = 60;
        double expectedVolume = maxVolume;
        DeviceRegistry registry = new();
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:01,90.0,%,Ok");
        StereoSpeaker speaker = NewSpeaker(registry, maxVolume: maxVolume, path: path);

        // Act
        DevicePoller.PollOnce(registry);

        // Assert
        Assert.AreEqual(expectedVolume, speaker.Volume);
    }

    /// <summary>
    /// A speaker created with a standard placement should take that
    /// placement's position, focus and data file.
    /// </summary>
    [TestMethod]
    public void APlacementGivesThePositionTheFocusAndTheDataFile()
    {
        // Arrange
        SpeakerPlacement expectedPlacement = SpeakerPlacements.Rear;
        string expectedPath = DataFilePaths.StereoSpeaker(expectedPlacement);

        // Act
        StereoSpeaker speaker = new(expectedPlacement);

        // Assert
        Assert.AreEqual(expectedPlacement.Position, speaker.Position);
        Assert.AreEqual(expectedPlacement.Focus, speaker.FocusPosition);
        Assert.AreEqual(expectedPath, speaker.DataFilePath);
    }

    /// <summary>
    /// A speaker created without arguments should use the front left placement.
    /// </summary>
    [TestMethod]
    public void ASpeakerWithNoArgumentsUsesTheFrontLeftPlacement()
    {
        // Arrange
        SpeakerPlacement expectedPlacement = SpeakerPlacements.FrontLeft;

        // Act
        StereoSpeaker speaker = new();

        // Assert
        Assert.AreEqual(expectedPlacement.Position, speaker.Position);
        Assert.AreEqual(expectedPlacement.Focus, speaker.FocusPosition);
    }

    /// <summary>
    /// A speaker created from explicit positions should keep both of them,
    /// and the focus should differ from the position.
    /// </summary>
    [TestMethod]
    public void ExplicitPositionsAreKeptThroughTheManager()
    {
        // Arrange
        Position3D expectedPosition = new(2, -4, 1);
        Position3D expectedFocus = new(0.5, 0, 0);
        DeviceRegistry registry = new();

        // Act
        StereoSpeaker? speaker = StereoSpeakerManager.CreateDevice(
            new CreateStereoSpeakerArgs(
                expectedPosition, expectedFocus, DataFilePath: DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry);

        // Assert
        Assert.IsNotNull(speaker);
        Assert.AreEqual(expectedPosition, speaker.Position);
        Assert.AreEqual(expectedFocus, speaker.FocusPosition);
    }

    /// <summary>
    /// The focus position should be movable while the position stays put.
    /// </summary>
    [TestMethod]
    public void TheFocusCanMoveWhileThePositionStaysPut()
    {
        // Arrange
        Position3D newFocus = new(3, 1, 0);
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry);
        Position3D expectedPosition = speaker.Position;

        // Act
        speaker.FocusPosition = newFocus;

        // Assert
        Assert.AreEqual(newFocus, speaker.FocusPosition);
        Assert.AreEqual(expectedPosition, speaker.Position);
    }
}
