namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the show state.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class ShowStateTests
{
    /// <summary>
    /// A new show state should not be playing.
    /// </summary>
    [TestMethod]
    public void NewShowIsNotPlaying()
    {
        // Arrange and Act
        ShowState show = new();

        // Assert
        Assert.IsFalse(show.Playing);
    }

    /// <summary>
    /// Starting the show should mark it as playing and raise started once.
    /// </summary>
    [TestMethod]
    public void StartingMarksTheShowAsPlayingAndRaisesStarted()
    {
        // Arrange
        ShowState show = new();
        int startedCount = 0;
        show.Started += (_, _) => startedCount++;
        int expectedStartedCount = 1;

        // Act
        bool started = show.Start();

        // Assert
        Assert.IsTrue(started);
        Assert.IsTrue(show.Playing);
        Assert.AreEqual(expectedStartedCount, startedCount);
    }

    /// <summary>
    /// Starting a show that is already playing should do nothing.
    /// </summary>
    [TestMethod]
    public void StartingTwiceRaisesStartedOnce()
    {
        // Arrange
        ShowState show = new();
        int startedCount = 0;
        show.Started += (_, _) => startedCount++;
        int expectedStartedCount = 1;
        show.Start();

        // Act
        bool startedAgain = show.Start();

        // Assert
        Assert.IsFalse(startedAgain);
        Assert.AreEqual(expectedStartedCount, startedCount);
    }

    /// <summary>
    /// Ending a playing show should mark it as stopped and raise ended once.
    /// </summary>
    [TestMethod]
    public void EndingStopsTheShowAndRaisesEnded()
    {
        // Arrange
        ShowState show = new();
        show.Start();
        int endedCount = 0;
        show.Ended += (_, _) => endedCount++;
        int expectedEndedCount = 1;

        // Act
        bool ended = show.End();

        // Assert
        Assert.IsTrue(ended);
        Assert.IsFalse(show.Playing);
        Assert.AreEqual(expectedEndedCount, endedCount);
    }

    /// <summary>
    /// Ending a show that is not playing should do nothing.
    /// </summary>
    [TestMethod]
    public void EndingAShowThatIsNotPlayingRaisesNothing()
    {
        // Arrange
        ShowState show = new();
        int endedCount = 0;
        show.Ended += (_, _) => endedCount++;
        int expectedEndedCount = 0;

        // Act
        bool ended = show.End();

        // Assert
        Assert.IsFalse(ended);
        Assert.AreEqual(expectedEndedCount, endedCount);
    }

    /// <summary>
    /// A show that ended should be able to start again.
    /// </summary>
    [TestMethod]
    public void AShowCanStartAgainAfterItEnded()
    {
        // Arrange
        ShowState show = new();
        show.Start();
        show.End();

        // Act
        bool started = show.Start();

        // Assert
        Assert.IsTrue(started);
        Assert.IsTrue(show.Playing);
    }

    /// <summary>
    /// A listener should already see the show as playing when started is raised.
    /// </summary>
    [TestMethod]
    public void ListenersSeeTheShowAsPlayingWhenStartedIsRaised()
    {
        // Arrange
        ShowState show = new();
        bool playingInHandler = false;
        show.Started += (_, _) => playingInHandler = show.Playing;

        // Act
        show.Start();

        // Assert
        Assert.IsTrue(playingInHandler);
    }
}
