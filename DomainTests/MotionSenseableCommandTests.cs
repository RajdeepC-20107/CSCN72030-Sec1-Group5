namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify commands for motion-senseable objects.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class MotionSenseableCommandTests
{
    /// <summary>
    /// Setting a seat as occupied should update the subscribed seat.
    /// </summary>
    [TestMethod]
    public void SetSeatOccupiedUpdatesTheSeat()
    {
        // Arrange
        MotionSenseableRegistry senseables = new();
        DeviceRegistry devices = new();
        Seat seat = SeatManager.CreateSeat(new CreateSeatArgs(new Position3D(0, 0, 0)), senseables)!;
        int versionBefore = senseables.Version;

        // Act
        new CommandBus().PublishCommand(
            new SetSeatOccupiedCommand(),
            new SetSeatOccupiedCommandArgs([(seat, true)]),
            senseables,
            devices);

        // Assert
        Assert.IsTrue(seat.SeatedOn);
        Assert.AreEqual(versionBefore + 1, senseables.Version);
    }

    /// <summary>
    /// Setting the same occupied state again should not bump the device version.
    /// </summary>
    [TestMethod]
    public void SetSeatOccupiedDoesNotChangeWhenUnchanged()
    {
        // Arrange
        MotionSenseableRegistry senseables = new();
        DeviceRegistry devices = new();
        Seat seat = SeatManager.CreateSeat(new CreateSeatArgs(new Position3D(0, 0, 0)), senseables)!;
        int versionBefore = senseables.Version;

        // Act
        new CommandBus().PublishCommand(
            new SetSeatOccupiedCommand(),
            new SetSeatOccupiedCommandArgs([(seat, false)]),
            senseables,
            devices);

        // Assert
        Assert.IsFalse(seat.SeatedOn);
        Assert.AreEqual(versionBefore, senseables.Version);
    }

    /// <summary>
    /// Setting a door open should update the subscribed door.
    /// </summary>
    [TestMethod]
    public void SetEntranceDoorOpenUpdatesTheDoor()
    {
        // Arrange
        MotionSenseableRegistry senseables = new();
        DeviceRegistry devices = new();
        EntranceDoor door = EntranceDoorManager.CreateEntranceDoor(new CreateEntranceDoorArgs(), senseables)!;
        int versionBefore = senseables.Version;

        // Act
        new CommandBus().PublishCommand(
            new SetEntranceDoorOpenCommand(),
            new SetEntranceDoorOpenCommandArgs([(door, true)]),
            senseables,
            devices);

        // Assert
        Assert.IsTrue(door.Opened);
        Assert.AreEqual(versionBefore + 1, senseables.Version);
    }
}
