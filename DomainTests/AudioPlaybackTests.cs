namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for the audio playback device and its command.
/// </summary>
[TestClass]
public sealed class AudioPlaybackTests
{
    /// <summary>
    /// Creates a playback device on a fake controller, subscribed to the registry.
    /// </summary>
    private static AudioPlayback NewPlayback(
        DeviceRegistry registry,
        FakePlaybackController controller)
    {
        AudioPlayback playback = new(controller);
        registry.Subscribe(playback);
        return playback;
    }

    /// <summary>
    /// Each device method should forward to the matching controller request.
    /// </summary>
    [TestMethod]
    public void DeviceForwardsEveryRequestToTheController()
    {
        // Arrange
        FakePlaybackController controller = new();
        AudioPlayback playback = new(controller);

        // Act
        playback.Play();
        playback.Pause();
        playback.TogglePlayPause();
        playback.NextTrack();
        playback.PreviousTrack();
        playback.Seek(30);

        // Assert
        CollectionAssert.AreEqual(
            new[] { "Play", "Pause", "TogglePlayPause", "NextTrack", "PreviousTrack", "Seek" },
            controller.Calls);
        Assert.AreEqual(30, controller.LastSeekPosition);
    }

    /// <summary>
    /// A play command should reach the device and record its success.
    /// </summary>
    [TestMethod]
    public void PlayCommandReachesTheDeviceAndRecordsSuccess()
    {
        // Arrange
        DeviceRegistry registry = new();
        FakePlaybackController controller = new();
        AudioPlayback playback = NewPlayback(registry, controller);
        PlaybackOutcome outcome = new();

        // Act
        CommandBus.Publish(
            new AudioPlaybackCommand(),
            new AudioPlaybackCommandArgs([playback.Guid], AudioPlaybackAction.Play, null, outcome),
            registry);

        // Assert
        CollectionAssert.AreEqual(new[] { "Play" }, controller.Calls);
        Assert.AreEqual(1, outcome.Results.Count);
        Assert.IsNull(outcome.FirstFailure);
    }

    /// <summary>
    /// A failing controller should show up as a failure in the outcome, not
    /// be swallowed.
    /// </summary>
    [TestMethod]
    public void FailingControllerIsReportedInTheOutcome()
    {
        // Arrange
        DeviceRegistry registry = new();
        FakePlaybackController controller = new()
        {
            Result = PlaybackResult.Failure(PlaybackStatus.NoPlayer, "Nothing to play.")
        };
        AudioPlayback playback = NewPlayback(registry, controller);
        PlaybackOutcome outcome = new();

        // Act
        CommandBus.Publish(
            new AudioPlaybackCommand(),
            new AudioPlaybackCommandArgs([playback.Guid], AudioPlaybackAction.Play, null, outcome),
            registry);

        // Assert
        Assert.IsNotNull(outcome.FirstFailure);
        Assert.AreEqual(PlaybackStatus.NoPlayer, outcome.FirstFailure.Status);
    }

    /// <summary>
    /// A command naming a device that is not subscribed should record
    /// DeviceNotFound and leave the controller alone.
    /// </summary>
    [TestMethod]
    public void UnknownDeviceIsReportedAsNotFound()
    {
        // Arrange
        DeviceRegistry registry = new();
        FakePlaybackController controller = new();
        NewPlayback(registry, controller);
        PlaybackOutcome outcome = new();

        // Act
        CommandBus.Publish(
            new AudioPlaybackCommand(),
            new AudioPlaybackCommandArgs([Guid.NewGuid()], AudioPlaybackAction.Pause, null, outcome),
            registry);

        // Assert
        Assert.AreEqual(0, controller.Calls.Count);
        Assert.IsNotNull(outcome.FirstFailure);
        Assert.AreEqual(PlaybackStatus.DeviceNotFound, outcome.FirstFailure.Status);
    }

    /// <summary>
    /// A seek command without a position should be refused.
    /// </summary>
    [TestMethod]
    public void SeekWithoutAPositionIsRefused()
    {
        // Arrange
        DeviceRegistry registry = new();
        FakePlaybackController controller = new();
        AudioPlayback playback = NewPlayback(registry, controller);
        PlaybackOutcome outcome = new();

        // Act
        CommandBus.Publish(
            new AudioPlaybackCommand(),
            new AudioPlaybackCommandArgs([playback.Guid], AudioPlaybackAction.Seek, null, outcome),
            registry);

        // Assert
        Assert.AreEqual(0, controller.Calls.Count);
        Assert.IsNotNull(outcome.FirstFailure);
        Assert.AreEqual(PlaybackStatus.InvalidArgument, outcome.FirstFailure.Status);
    }

    /// <summary>
    /// A seek command should pass its position to the controller.
    /// </summary>
    [TestMethod]
    public void SeekCommandPassesThePosition()
    {
        // Arrange
        DeviceRegistry registry = new();
        FakePlaybackController controller = new();
        AudioPlayback playback = NewPlayback(registry, controller);

        // Act
        CommandBus.Publish(
            new AudioPlaybackCommand(),
            new AudioPlaybackCommandArgs([playback.Guid], AudioPlaybackAction.Seek, 90),
            registry);

        // Assert
        Assert.AreEqual(90, controller.LastSeekPosition);
    }

    /// <summary>
    /// Playback state lives in the player, so a playback command should not
    /// bump the registry version.
    /// </summary>
    [TestMethod]
    public void PlaybackCommandKeepsTheRegistryVersion()
    {
        // Arrange
        DeviceRegistry registry = new();
        FakePlaybackController controller = new();
        AudioPlayback playback = NewPlayback(registry, controller);
        int versionBefore = registry.Version;

        // Act
        CommandBus.Publish(
            new AudioPlaybackCommand(),
            new AudioPlaybackCommandArgs([playback.Guid], AudioPlaybackAction.Play),
            registry);

        // Assert
        Assert.AreEqual(versionBefore, registry.Version);
    }

    /// <summary>
    /// The device should expose the controller's state read.
    /// </summary>
    [TestMethod]
    public void DeviceExposesTheControllerState()
    {
        // Arrange
        PlaybackState expected = new(true, true, "Song", null, null, "com.example.Player", 5, 100, 1);
        FakePlaybackController controller = new() { State = expected };
        AudioPlayback playback = new(controller);

        // Act
        PlaybackResult result = playback.TryGetState(out PlaybackState state);

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(expected, state);
    }
}
