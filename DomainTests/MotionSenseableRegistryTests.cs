namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the registry for the things
/// motion sensors observe.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class MotionSenseableRegistryTests
{
    /// <summary>
    /// Subscribing the same object twice should keep it once.
    /// </summary>
    [TestMethod]
    public void SubscribingTwiceKeepsOneCopy()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        Seat seat = new(new Position3D(0, 0, 0));
        int expectedCount = 1;

        // Act
        bool first = registry.Subscribe(seat);
        bool second = registry.Subscribe(seat);
        IReadOnlyList<IMotionSenseable> all = registry.GetAll();

        // Assert
        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.HasCount(expectedCount, all);
    }

    /// <summary>
    /// Unsubscribing an object should remove it, and unsubscribing it again
    /// should report that nothing was removed.
    /// </summary>
    [TestMethod]
    public void UnsubscribeRemovesOnlyOnce()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        EntranceDoor door = new();
        registry.Subscribe(door);

        // Act
        bool first = registry.Unsubscribe(door);
        bool second = registry.Unsubscribe(door);
        IReadOnlyList<IMotionSenseable> all = registry.GetAll();

        // Assert
        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.IsEmpty(all);
    }

    /// <summary>
    /// Getting an object by GUID should find a subscribed one and return
    /// null for an unknown one.
    /// </summary>
    [TestMethod]
    public void GetFindsSubscribedObjectsOnly()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        Seat seat = new(new Position3D(0, 0, 0));
        registry.Subscribe(seat);
        Guid unknown = Guid.NewGuid();

        // Act
        IMotionSenseable? found = registry.Get(seat.Guid);
        IMotionSenseable? missing = registry.Get(unknown);

        // Assert
        Assert.AreSame(seat, found);
        Assert.IsNull(missing);
    }

    /// <summary>
    /// Getting objects by type should return only that type.
    /// </summary>
    [TestMethod]
    public void GetAllOfTypeReturnsOnlyThatType()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        Seat firstSeat = new(new Position3D(0, 0, 0));
        Seat secondSeat = new(new Position3D(1, 0, 0));
        EntranceDoor door = new();
        registry.Subscribe(firstSeat);
        registry.Subscribe(secondSeat);
        registry.Subscribe(door);
        int expectedSeatCount = 2;
        int expectedDoorCount = 1;

        // Act
        IReadOnlyList<Seat> seats = registry.GetAllOfType<Seat>();
        IReadOnlyList<EntranceDoor> doors = registry.GetAllOfType<EntranceDoor>();

        // Assert
        Assert.HasCount(expectedSeatCount, seats);
        Assert.Contains(firstSeat, seats);
        Assert.Contains(secondSeat, seats);
        Assert.HasCount(expectedDoorCount, doors);
        Assert.Contains(door, doors);
    }
}
