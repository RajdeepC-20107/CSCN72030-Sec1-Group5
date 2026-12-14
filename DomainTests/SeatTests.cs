namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of a seat.
/// </summary>
[TestClass]
public sealed class SeatTests
{
    /// <summary>
    /// A new seat should be empty and keep the position it was given.
    /// </summary>
    [TestMethod]
    public void NewSeatIsEmptyAndKeepsItsPosition()
    {
        // Arrange
        Position3D expectedPosition = new(1.5, 2.5, 0.5);

        // Act
        Seat seat = new(expectedPosition);

        // Assert
        Assert.IsFalse(seat.SeatedOn);
        Assert.AreEqual(expectedPosition, seat.Position);
    }

    /// <summary>
    /// Sitting on a seat should raise the changed event once.
    /// </summary>
    [TestMethod]
    public void SittingRaisesChangedOnce()
    {
        // Arrange
        Seat seat = new(new Position3D(0, 0, 0));
        int raisedCount = 0;
        seat.Changed += (_, _) => raisedCount++;
        int expectedRaisedCount = 1;

        // Act
        seat.SeatedOn = true;

        // Assert
        Assert.IsTrue(seat.SeatedOn);
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// Setting the value the seat already has should raise nothing.
    /// </summary>
    [TestMethod]
    public void SettingTheSameValueRaisesNothing()
    {
        // Arrange
        Seat seat = new(new Position3D(0, 0, 0));
        seat.SeatedOn = true;
        int raisedCount = 0;
        seat.Changed += (_, _) => raisedCount++;
        int expectedRaisedCount = 0;

        // Act
        seat.SeatedOn = true;

        // Assert
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// Standing up from a seat should raise the changed event.
    /// </summary>
    [TestMethod]
    public void StandingUpRaisesChanged()
    {
        // Arrange
        Seat seat = new(new Position3D(0, 0, 0));
        seat.SeatedOn = true;
        int raisedCount = 0;
        seat.Changed += (_, _) => raisedCount++;
        int expectedRaisedCount = 1;

        // Act
        seat.SeatedOn = false;

        // Assert
        Assert.IsFalse(seat.SeatedOn);
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// Two seats should never share a GUID.
    /// </summary>
    [TestMethod]
    public void SeatsHaveDifferentGuids()
    {
        // Arrange
        Seat first = new(new Position3D(0, 0, 0));
        Seat second = new(new Position3D(0, 0, 0));

        // Act
        bool same = first.Guid == second.Guid;

        // Assert
        Assert.IsFalse(same);
    }
}
