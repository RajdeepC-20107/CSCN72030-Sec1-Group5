namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for the MediaRemote playback controller, using a fake native layer.
/// </summary>
[TestClass]
public sealed class MediaRemotePlaybackControllerTests
{
    /// <summary>
    /// Creates a controller that gives up quickly, so a player that ignores
    /// commands does not slow the tests down.
    /// </summary>
    private static MediaRemotePlaybackController NewController(FakeMediaRemoteBridge bridge) =>
        new(bridge, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(10));

    /// <summary>
    /// Playing a paused player should send the play command and succeed
    /// once the player reports it is playing.
    /// </summary>
    [TestMethod]
    public void PlayStartsAPausedPlayer()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { IsPlaying = false };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Play();

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.IsTrue(bridge.IsPlaying);
        CollectionAssert.AreEqual(new[] { 0 }, bridge.SentCommands);
    }

    /// <summary>
    /// Playing a player that is already playing should send nothing, so a
    /// repeated Play can never pause it.
    /// </summary>
    [TestMethod]
    public void PlayOnAPlayingPlayerSendsNothing()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { IsPlaying = true };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Play();

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, bridge.SentCommands.Count);
        Assert.IsTrue(bridge.IsPlaying);
    }

    /// <summary>
    /// Pausing a playing player should send the pause command and succeed.
    /// </summary>
    [TestMethod]
    public void PausePausesAPlayingPlayer()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { IsPlaying = true };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Pause();

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.IsFalse(bridge.IsPlaying);
        CollectionAssert.AreEqual(new[] { 1 }, bridge.SentCommands);
    }

    /// <summary>
    /// Pausing when nothing is registered as the player should succeed
    /// without sending anything: there is nothing left to pause.
    /// </summary>
    [TestMethod]
    public void PauseWithNoPlayerSucceedsWithoutSending()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { HasPlayer = false };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Pause();

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, bridge.SentCommands.Count);
    }

    /// <summary>
    /// Playing when nothing is registered as the player should fail with
    /// NoPlayer rather than report success.
    /// </summary>
    [TestMethod]
    public void PlayWithNoPlayerFailsWithNoPlayer()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { HasPlayer = false };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Play();

        // Assert
        Assert.AreEqual(PlaybackStatus.NoPlayer, result.Status);
        Assert.AreEqual(0, bridge.SentCommands.Count);
    }

    /// <summary>
    /// A player that accepts the command but does not change state should
    /// produce NotConfirmed, not success.
    /// </summary>
    [TestMethod]
    public void PlayFailsWhenThePlayerIgnoresTheCommand()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { IsPlaying = false, PlayerObeys = false };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Play();

        // Assert
        Assert.AreEqual(PlaybackStatus.NotConfirmed, result.Status);
        CollectionAssert.AreEqual(new[] { 0 }, bridge.SentCommands);
    }

    /// <summary>
    /// Toggling should flip the player and confirm the flip.
    /// </summary>
    [TestMethod]
    public void ToggleFlipsThePlayer()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { IsPlaying = true };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.TogglePlayPause();

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.IsFalse(bridge.IsPlaying);
        CollectionAssert.AreEqual(new[] { 2 }, bridge.SentCommands);
    }

    /// <summary>
    /// Next and previous should send commands 4 and 5.
    /// </summary>
    [TestMethod]
    public void NextAndPreviousSendTheirCommands()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { IsPlaying = true };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult next = controller.NextTrack();
        PlaybackResult previous = controller.PreviousTrack();

        // Assert
        Assert.IsTrue(next.Succeeded);
        Assert.IsTrue(previous.Succeeded);
        CollectionAssert.AreEqual(new[] { 4, 5 }, bridge.SentCommands);
    }

    /// <summary>
    /// Seeking should pass the position to the native layer.
    /// </summary>
    [TestMethod]
    public void SeekPassesThePosition()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new();
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Seek(42.5);

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(42.5, bridge.LastElapsed);
    }

    /// <summary>
    /// A negative or non-finite seek position should be refused.
    /// </summary>
    [TestMethod]
    public void SeekRefusesAnInvalidPosition()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new();
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult negative = controller.Seek(-1);
        PlaybackResult notANumber = controller.Seek(double.NaN);

        // Assert
        Assert.AreEqual(PlaybackStatus.InvalidArgument, negative.Status);
        Assert.AreEqual(PlaybackStatus.InvalidArgument, notANumber.Status);
        Assert.IsNull(bridge.LastElapsed);
    }

    /// <summary>
    /// The state should carry what the player reports.
    /// </summary>
    [TestMethod]
    public void TryGetStateReadsThePlayerState()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { IsPlaying = true, Title = "Song", BundleId = "com.example.Player" };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.TryGetState(out PlaybackState state);

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.IsTrue(state.HasPlayer);
        Assert.IsTrue(state.IsPlaying);
        Assert.AreEqual("Song", state.Title);
        Assert.AreEqual("com.example.Player", state.BundleId);
        Assert.AreEqual(12.5, state.ElapsedSeconds);
        Assert.AreEqual(200.0, state.DurationSeconds);
        Assert.AreEqual(1.0, state.PlaybackRate);
    }

    /// <summary>
    /// A blocked macOS version should surface as Unsupported on every request.
    /// </summary>
    [TestMethod]
    public void UnsupportedMacOSIsReportedAsUnsupported()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { Code = MediaRemoteCodes.UnsupportedOs };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult play = controller.Play();
        PlaybackResult state = controller.TryGetState(out PlaybackState read);

        // Assert
        Assert.AreEqual(PlaybackStatus.Unsupported, play.Status);
        Assert.AreEqual(PlaybackStatus.Unsupported, state.Status);
        Assert.AreEqual(PlaybackState.Empty, read);
    }

    /// <summary>
    /// A missing native library should surface as Unavailable.
    /// </summary>
    [TestMethod]
    public void MissingLibraryIsReportedAsUnavailable()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { Code = MediaRemoteCodes.LoadFailed };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.Pause();

        // Assert
        Assert.AreEqual(PlaybackStatus.Unavailable, result.Status);
    }

    /// <summary>
    /// A native timeout should surface as Timeout.
    /// </summary>
    [TestMethod]
    public void NativeTimeoutIsReportedAsTimeout()
    {
        // Arrange
        FakeMediaRemoteBridge bridge = new() { Code = MediaRemoteCodes.Timeout };
        MediaRemotePlaybackController controller = NewController(bridge);

        // Act
        PlaybackResult result = controller.TogglePlayPause();

        // Assert
        Assert.AreEqual(PlaybackStatus.Timeout, result.Status);
    }
}
