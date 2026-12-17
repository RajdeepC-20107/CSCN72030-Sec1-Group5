namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the entrance door manager.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class EntranceDoorManagerTests
{
    /// <summary>
    /// Creating a door should subscribe it to the registry with its initial state.
    /// </summary>
    [TestMethod]
    public void CreateEntranceDoorSubscribesTheDoor()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        bool expectedOpened = true;

        // Act
        EntranceDoor? door = EntranceDoorManager.CreateEntranceDoor(
            new CreateEntranceDoorArgs(expectedOpened), registry);

        // Assert
        Assert.IsNotNull(door);
        Assert.AreEqual(expectedOpened, door.Opened);
        Assert.AreSame(door, registry.Get(door.Guid));
    }

    /// <summary>
    /// Removing a door by GUID should unsubscribe it.
    /// </summary>
    [TestMethod]
    public void RemoveEntranceDoorByGuidUnsubscribesTheDoor()
    {
        // Arrange
        MotionSenseableRegistry registry = new();
        EntranceDoor door = EntranceDoorManager.CreateEntranceDoor(new CreateEntranceDoorArgs(), registry)!;

        // Act
        bool removed = EntranceDoorManager.RemoveEntranceDoor(door.Guid, registry);
        bool removedAgain = EntranceDoorManager.RemoveEntranceDoor(door.Guid, registry);

        // Assert
        Assert.IsTrue(removed);
        Assert.IsFalse(removedAgain);
        Assert.IsNull(registry.Get(door.Guid));
    }
}
