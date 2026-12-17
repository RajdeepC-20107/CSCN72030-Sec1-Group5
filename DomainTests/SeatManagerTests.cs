namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the seat manager.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class SeatManagerTests
{
    /// <summary>
    /// Creating a seat should subscribe it to the registry.
    /// </summary>
    [TestMethod]
    public void CreateSeatSubscribesTheSeat()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        Position3D position = new(1, 2, 3);

        // Act
        Seat? seat = SeatManager.CreateSeat(new CreateSeatArgs(position), registry);

        // Assert
        Assert.IsNotNull(seat);
        Assert.AreEqual(position, seat.Position);
        Assert.AreSame(seat, registry.Get(seat.Guid));
    }

    /// <summary>
    /// Removing a seat by GUID should unsubscribe it.
    /// </summary>
    [TestMethod]
    public void RemoveSeatByGuidUnsubscribesTheSeat()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        Seat seat = SeatManager.CreateSeat(new CreateSeatArgs(new Position3D(0, 0, 0)), registry)!;

        // Act
        bool removed = SeatManager.RemoveSeat(seat.Guid, registry);
        bool removedAgain = SeatManager.RemoveSeat(seat.Guid, registry);

        // Assert
        Assert.IsTrue(removed);
        Assert.IsFalse(removedAgain);
        Assert.IsNull(registry.Get(seat.Guid));
    }
}
