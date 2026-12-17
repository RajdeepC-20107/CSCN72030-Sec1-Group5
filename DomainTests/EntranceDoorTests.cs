namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the entrance door.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class EntranceDoorTests
{
    /// <summary>
    /// A new door should be closed.
    /// </summary>
    [TestMethod]
    public void NewDoorIsClosed()
    {
        // Arrange and Act
        EntranceDoor door = new();

        // Assert
        Assert.IsFalse(door.Opened);
    }

    /// <summary>
    /// Opening the door should raise the changed event once.
    /// </summary>
    [TestMethod]
    public void OpeningRaisesChangedOnce()
    {
        // Arrange
        EntranceDoor door = new();
        int raisedCount = 0;
        door.Changed += (_, _) => raisedCount++;
        int expectedRaisedCount = 1;

        // Act
        door.Opened = true;

        // Assert
        Assert.IsTrue(door.Opened);
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// Setting the value the door already has should raise nothing.
    /// </summary>
    [TestMethod]
    public void SettingTheSameValueRaisesNothing()
    {
        // Arrange
        EntranceDoor door = new();
        int raisedCount = 0;
        door.Changed += (_, _) => raisedCount++;
        int expectedRaisedCount = 0;

        // Act
        door.Opened = false;

        // Assert
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// Closing an open door should raise the changed event.
    /// </summary>
    [TestMethod]
    public void ClosingRaisesChanged()
    {
        // Arrange
        EntranceDoor door = new();
        door.Opened = true;
        int raisedCount = 0;
        door.Changed += (_, _) => raisedCount++;
        int expectedRaisedCount = 1;

        // Act
        door.Opened = false;

        // Assert
        Assert.IsFalse(door.Opened);
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// The change count should go up with every change and stay put when the
    /// same value is set again.
    /// </summary>
    [TestMethod]
    public void ChangeCountCountsOnlyRealChanges()
    {
        // Arrange
        EntranceDoor door = new();
        long expectedCountAtStart = 0;
        long expectedCountAfterTwoChanges = 2;

        // Act
        long countAtStart = door.ChangeCount;
        door.Opened = true;
        door.Opened = true;
        door.Opened = false;
        long countAfterTwoChanges = door.ChangeCount;

        // Assert
        Assert.AreEqual(expectedCountAtStart, countAtStart);
        Assert.AreEqual(expectedCountAfterTwoChanges, countAfterTwoChanges);
    }
}
