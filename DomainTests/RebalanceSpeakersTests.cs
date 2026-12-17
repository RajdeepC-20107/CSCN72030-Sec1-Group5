namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for rebalancing speakers for the people in the theatre.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class RebalanceSpeakersTests
{
    private const double DELTA = 1e-9;

    /// <summary>
    /// Creates a speaker at a position, subscribed to the registry, with a
    /// starting volume and an optional maximum.
    /// </summary>
    private static StereoSpeaker NewSpeaker(
        DeviceRegistry registry,
        Position3D position,
        double volume,
        double? maxVolume = null)
    {
        StereoSpeaker speaker = StereoSpeakerManager.CreateDevice(
            new CreateStereoSpeakerArgs(
                position,
                new Position3D(0, 0, 0),
                maxVolume,
                DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(3))),
            registry)!;
        StereoSpeakerManager.SetVolume([(speaker, volume)], registry);
        return speaker;
    }

    /// <summary>
    /// Every speaker's focus should move to the middle of the targets.
    /// </summary>
    [TestMethod]
    public void TheFocusMovesToTheMiddleOfTheTargets()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker first = NewSpeaker(registry, new Position3D(0, -5, 1), 40);
        StereoSpeaker second = NewSpeaker(registry, new Position3D(4, -5, 1), 40);
        List<Position3D> targets = [new Position3D(0, 0, 0), new Position3D(4, 0, 0)];
        Position3D expectedFocus = new(2, 0, 0);

        // Act
        StereoSpeakerManager.Rebalance([first, second], targets, registry);

        // Assert
        Assert.AreEqual(expectedFocus, first.FocusPosition);
        Assert.AreEqual(expectedFocus, second.FocusPosition);
    }

    /// <summary>
    /// A speaker further from the focus should be louder than a closer one,
    /// in proportion to the distance.
    /// </summary>
    [TestMethod]
    public void VolumesFollowTheDistanceFromTheFocus()
    {
        // Arrange
        DeviceRegistry registry = new();
        double startVolume = 40;
        double nearDistance = 3;
        double farDistance = 6;
        double meanDistance = (nearDistance + farDistance) / 2;
        double expectedNearVolume = startVolume * nearDistance / meanDistance;
        double expectedFarVolume = startVolume * farDistance / meanDistance;
        StereoSpeaker near = NewSpeaker(registry, new Position3D(2, -nearDistance, 0), startVolume);
        StereoSpeaker far = NewSpeaker(registry, new Position3D(2, -farDistance, 0), startVolume);

        // Act
        StereoSpeakerManager.Rebalance([near, far], [new Position3D(2, 0, 0)], registry);

        // Assert
        Assert.AreEqual(expectedNearVolume, near.Volume, DELTA);
        Assert.AreEqual(expectedFarVolume, far.Volume, DELTA);
    }

    /// <summary>
    /// The average volume of the speakers should stay the same.
    /// </summary>
    [TestMethod]
    public void TheAverageVolumeStaysTheSame()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker first = NewSpeaker(registry, new Position3D(0, -4, 0), 20);
        StereoSpeaker second = NewSpeaker(registry, new Position3D(5, -2, 0), 50);
        StereoSpeaker third = NewSpeaker(registry, new Position3D(2, 6, 0), 35);
        double expectedAverage = (first.Volume + second.Volume + third.Volume) / 3;

        // Act
        StereoSpeakerManager.Rebalance([first, second, third], [new Position3D(2, 0, 0)], registry);
        double average = (first.Volume + second.Volume + third.Volume) / 3;

        // Assert
        Assert.AreEqual(expectedAverage, average, DELTA);
    }

    /// <summary>
    /// A speaker should never be pushed above its maximum volume.
    /// </summary>
    [TestMethod]
    public void NoSpeakerGoesAboveItsMaximum()
    {
        // Arrange
        DeviceRegistry registry = new();
        double maxVolume = 30;
        StereoSpeaker near = NewSpeaker(registry, new Position3D(2, -1, 0), 40);
        StereoSpeaker far = NewSpeaker(registry, new Position3D(2, -9, 0), 40, maxVolume);

        // Act
        StereoSpeakerManager.Rebalance([near, far], [new Position3D(2, 0, 0)], registry);

        // Assert
        Assert.AreEqual(maxVolume, far.Volume);
    }

    /// <summary>
    /// Rebalancing with no targets should change nothing and keep the version.
    /// </summary>
    [TestMethod]
    public void NoTargetsChangesNothing()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker speaker = NewSpeaker(registry, new Position3D(2, -4, 0), 40);
        Position3D expectedFocus = speaker.FocusPosition;
        double expectedVolume = speaker.Volume;
        int expectedVersion = registry.Version;

        // Act
        StereoSpeakerManager.Rebalance([speaker], [], registry);

        // Assert
        Assert.AreEqual(expectedFocus, speaker.FocusPosition);
        Assert.AreEqual(expectedVolume, speaker.Volume);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// A rebalance that changes something should bump the version, and a
    /// second identical rebalance should not.
    /// </summary>
    [TestMethod]
    public void RebalancingTwiceBumpsTheVersionOnlyOnce()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker near = NewSpeaker(registry, new Position3D(2, -2, 0), 40);
        StereoSpeaker far = NewSpeaker(registry, new Position3D(2, -6, 0), 40);
        List<StereoSpeaker> speakers = [near, far];
        List<Position3D> targets = [new Position3D(2, 0, 0)];
        int versionBefore = registry.Version;
        int expectedVersionAfterFirst = versionBefore + 1;

        // Act
        StereoSpeakerManager.Rebalance(speakers, targets, registry);
        int versionAfterFirst = registry.Version;
        StereoSpeakerManager.Rebalance(speakers, targets, registry);
        int versionAfterSecond = registry.Version;

        // Assert
        Assert.AreEqual(expectedVersionAfterFirst, versionAfterFirst);
        Assert.AreEqual(versionAfterFirst, versionAfterSecond);
    }

    /// <summary>
    /// A speaker that is not subscribed should be left alone.
    /// </summary>
    [TestMethod]
    public void SpeakersThatAreNotSubscribedAreIgnored()
    {
        // Arrange
        DeviceRegistry registry = new();
        StereoSpeaker subscribed = NewSpeaker(registry, new Position3D(2, -4, 0), 40);
        StereoSpeaker stranger = new(new Position3D(2, -8, 0), new Position3D(9, 9, 9));
        Position3D expectedFocus = stranger.FocusPosition;
        double expectedVolume = stranger.Volume;

        // Act
        StereoSpeakerManager.Rebalance([subscribed, stranger], [new Position3D(2, 0, 0)], registry);

        // Assert
        Assert.AreEqual(expectedFocus, stranger.FocusPosition);
        Assert.AreEqual(expectedVolume, stranger.Volume);
    }

    /// <summary>
    /// Speakers that all sit on the focus should keep their volume.
    /// </summary>
    [TestMethod]
    public void SpeakersOnTheFocusKeepTheirVolume()
    {
        // Arrange
        DeviceRegistry registry = new();
        Position3D spot = new(2, 0, 0);
        double expectedVolume = 40;
        StereoSpeaker speaker = NewSpeaker(registry, spot, expectedVolume);

        // Act
        StereoSpeakerManager.Rebalance([speaker], [spot], registry);

        // Assert
        Assert.AreEqual(expectedVolume, speaker.Volume);
        Assert.AreEqual(spot, speaker.FocusPosition);
    }

    /// <summary>
    /// Rebalancing for the seats that are taken should focus on the middle of
    /// just those seats.
    /// </summary>
    [TestMethod]
    public void RebalancingForTakenSeatsFocusesOnThoseSeats()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        StereoSpeaker speaker = NewSpeaker(registry, new Position3D(1, -5, 1.5), 40);
        Seat first = new(new Position3D(0, 0, 0)) { SeatedOn = true };
        Seat empty = new(new Position3D(1, 0, 0));
        Seat third = new(new Position3D(2, 0, 0)) { SeatedOn = true };
        senseables.Subscribe(first);
        senseables.Subscribe(empty);
        senseables.Subscribe(third);
        Position3D expectedFocus = new(1, 0, 0);

        // Act
        bool rebalanced = StereoSpeakerManager.RebalanceToTakenSeats(registry, senseables);

        // Assert
        Assert.IsTrue(rebalanced);
        Assert.AreEqual(expectedFocus, speaker.FocusPosition);
    }

    /// <summary>
    /// With no seat taken there is nothing to focus on, so nothing should
    /// happen.
    /// </summary>
    [TestMethod]
    public void RebalancingWithNoSeatTakenDoesNothing()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        StereoSpeaker speaker = NewSpeaker(registry, new Position3D(1, -5, 1.5), 40);
        senseables.Subscribe(new Seat(new Position3D(0, 0, 0)));
        Position3D expectedFocus = speaker.FocusPosition;
        int expectedVersion = registry.Version;

        // Act
        bool rebalanced = StereoSpeakerManager.RebalanceToTakenSeats(registry, senseables);

        // Assert
        Assert.IsFalse(rebalanced);
        Assert.AreEqual(expectedFocus, speaker.FocusPosition);
        Assert.AreEqual(expectedVersion, registry.Version);
    }

    /// <summary>
    /// With no speakers there is nothing to rebalance.
    /// </summary>
    [TestMethod]
    public void RebalancingWithNoSpeakersDoesNothing()
    {
        // Arrange
        DeviceRegistry registry = new();
        MotionSenseableRegistry senseables = new();
        senseables.Subscribe(new Seat(new Position3D(0, 0, 0)) { SeatedOn = true });

        // Act
        bool rebalanced = StereoSpeakerManager.RebalanceToTakenSeats(registry, senseables);

        // Assert
        Assert.IsFalse(rebalanced);
    }
}
