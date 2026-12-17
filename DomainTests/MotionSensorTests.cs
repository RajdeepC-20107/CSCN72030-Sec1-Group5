namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class to verify the functionality of the motion sensor.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class MotionSensorTests
{
    /// <summary>
    /// A new sensor should cover the default number of seats, in a row.
    /// </summary>
    [TestMethod]
    public void NewSensorObservesNoObjectsByDefault()
    {
        // Act
        MotionSensor sensor = new(DataFileTestHelper.NewPath());

        // Assert
        Assert.IsEmpty(sensor.Observed);
        Assert.IsEmpty(sensor.Seats);
    }

    /// <summary>
    /// Bits above the seats the sensor covers should be ignored.
    /// </summary>
    [TestMethod]
    public void BitsAboveObservedSeatsAreIgnored()
    {
        // Arrange: 19 is binary 10011, so bits 1,2,5 set; only two observed seats.
        int[] expectedSeats = [1, 2];
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,19,seats,Ok");
        MotionSensor sensor = new(path);
        sensor.Observe(new Seat(new Position3D(0,0,0)));
        sensor.Observe(new Seat(new Position3D(1,0,0)));

        // Act
        sensor.Read();
        List<int> actualSeats = sensor.OccupiedSeatNumbers.ToList();

        // Assert
        CollectionAssert.AreEqual(expectedSeats, actualSeats);
    }

    /// <summary>
    /// A seat that is empty on the next reading should be set back to empty.
    /// </summary>
    [TestMethod]
    public void SeatsFollowEveryReading()
    {
        // Arrange
        int[] expectedAfterFirst = [1, 2];
        int[] expectedAfterSecond = [2];
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,3,seats,Ok",
            "2026-11-16T19:00:01,2,seats,Ok");
        MotionSensor sensor = new(path);
        sensor.Observe(new Seat(new Position3D(0,0,0)));
        sensor.Observe(new Seat(new Position3D(1,0,0)));
        sensor.Observe(new Seat(new Position3D(2,0,0)));
        sensor.Observe(new Seat(new Position3D(3,0,0)));

        // Act
        sensor.Read();
        List<int> afterFirst = sensor.OccupiedSeatNumbers.ToList();
        sensor.Read();
        List<int> afterSecond = sensor.OccupiedSeatNumbers.ToList();

        // Assert
        CollectionAssert.AreEqual(expectedAfterFirst, afterFirst);
        CollectionAssert.AreEqual(expectedAfterSecond, afterSecond);
    }

    /// <summary>
    /// A reading that is not Ok should leave the seats as they were.
    /// </summary>
    [TestMethod]
    public void FaultReadingKeepsTheLastSeats()
    {
        // Arrange
        int[] expectedSeats = [1];
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,1,seats,Ok",
            "2026-11-16T19:00:01,6,seats,Fault");
        MotionSensor sensor = new(path);
        sensor.Observe(new Seat(new Position3D(0,0,0)));

        // Act
        sensor.Read();
        sensor.Read();
        List<int> actualSeats = sensor.OccupiedSeatNumbers.ToList();

        // Assert
        CollectionAssert.AreEqual(expectedSeats, actualSeats);
    }

    /// <summary>
    /// A negative reading should leave every seat empty.
    /// </summary>
    [TestMethod]
    public void NegativeReadingEmptiesEverySeat()
    {
        // Arrange
        int expectedSeatCount = 0;
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,3,seats,Ok",
            "2026-11-16T19:00:01,-1,seats,Ok");
        MotionSensor sensor = new(path);
        sensor.Observe(new Seat(new Position3D(0,0,0)));
        sensor.Observe(new Seat(new Position3D(1,0,0)));

        // Act
        sensor.Read();
        sensor.Read();
        List<int> actualSeats = sensor.OccupiedSeatNumbers.ToList();

        // Assert
        Assert.HasCount(expectedSeatCount, actualSeats);
    }

    /// <summary>
    /// The sensed event should be raised once for every seat that changes.
    /// </summary>
    [TestMethod]
    public void SensedIsRaisedOncePerChangedSeat()
    {
        // Arrange: the second reading changes seat 2 only.
        int expectedRaisedAfterFirst = 1;
        int expectedRaisedAfterSecond = 2;
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,1,seats,Ok",
            "2026-11-16T19:00:01,3,seats,Ok");
        MotionSensor sensor = new(path);
        sensor.Observe(new Seat(new Position3D(0,0,0)));
        sensor.Observe(new Seat(new Position3D(1,0,0)));
        int raisedCount = 0;
        sensor.Sensed += (_, _) => raisedCount++;

        // Act
        sensor.Read();
        int raisedAfterFirst = raisedCount;
        sensor.Read();
        int raisedAfterSecond = raisedCount;

        // Assert
        Assert.AreEqual(expectedRaisedAfterFirst, raisedAfterFirst);
        Assert.AreEqual(expectedRaisedAfterSecond, raisedAfterSecond);
    }

    /// <summary>
    /// The sensed event should name the seat that changed.
    /// </summary>
    [TestMethod]
    public void SensedNamesTheChangedSeat()
    {
        // Arrange
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:00,4,seats,Ok");
        MotionSensor sensor = new(path);
        sensor.Observe(new Seat(new Position3D(0,0,0)));
        sensor.Observe(new Seat(new Position3D(1,0,0)));
        Seat expectedSeat = new(new Position3D(2,0,0));
        sensor.Observe(expectedSeat);
        IMotionSenseable? actualSenseable = null;
        sensor.Sensed += (_, senseable) => actualSenseable = senseable;

        // Act
        sensor.Read();

        // Assert
        Assert.AreSame(expectedSeat, actualSenseable);
    }

    /// <summary>
    /// A reading that changes nothing should raise nothing.
    /// </summary>
    [TestMethod]
    public void UnchangedReadingRaisesNothing()
    {
        // Arrange
        int expectedRaisedCount = 0;
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,0,seats,Ok",
            "2026-11-16T19:00:01,0,seats,Ok");
        MotionSensor sensor = new(path);
        sensor.Observe(new Seat(new Position3D(0,0,0)));
        int raisedCount = 0;
        sensor.Sensed += (_, _) => raisedCount++;

        // Act
        sensor.Read();
        sensor.Read();

        // Assert
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// An observed door should raise the sensed event when it opens.
    /// </summary>
    [TestMethod]
    public void ObservedDoorRaisesSensedWhenItOpens()
    {
        // Arrange
        MotionSensor sensor = new(DataFileTestHelper.NewPath());
        EntranceDoor door = new();
        IMotionSenseable? actualSenseable = null;
        sensor.Observe(door);
        sensor.Sensed += (_, senseable) => actualSenseable = senseable;

        // Act
        door.Opened = true;

        // Assert
        Assert.AreSame(door, actualSenseable);
    }

    /// <summary>
    /// Observing the same object twice should keep one subscription, so a
    /// change raises the event once.
    /// </summary>
    [TestMethod]
    public void ObservingTwiceRaisesOnce()
    {
        // Arrange
        int expectedRaisedCount = 1;
        MotionSensor sensor = new(DataFileTestHelper.NewPath());
        EntranceDoor door = new();
        int raisedCount = 0;
        sensor.Sensed += (_, _) => raisedCount++;

        // Act
        bool first = sensor.Observe(door);
        bool second = sensor.Observe(door);
        door.Opened = true;

        // Assert
        Assert.IsTrue(first);
        Assert.IsFalse(second);
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// A door that is no longer observed should raise nothing.
    /// </summary>
    [TestMethod]
    public void StoppedObservingRaisesNothing()
    {
        // Arrange
        int expectedRaisedCount = 0;
        MotionSensor sensor = new(DataFileTestHelper.NewPath());
        EntranceDoor door = new();
        sensor.Observe(door);
        int raisedCount = 0;
        sensor.Sensed += (_, _) => raisedCount++;

        // Act
        bool stopped = sensor.StopObserving(door);
        bool stoppedAgain = sensor.StopObserving(door);
        door.Opened = true;

        // Assert
        Assert.IsTrue(stopped);
        Assert.IsFalse(stoppedAgain);
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }

    /// <summary>
    /// Two sensors observing the same door should each raise their own event.
    /// </summary>
    [TestMethod]
    public void TwoSensorsObservingOneDoorEachRaise()
    {
        // Arrange
        int expectedRaisedCount = 2;
        MotionSensor first = new(DataFileTestHelper.NewPath());
        MotionSensor second = new(DataFileTestHelper.NewPath());
        EntranceDoor door = new();
        first.Observe(door);
        second.Observe(door);
        int raisedCount = 0;
        first.Sensed += (_, _) => raisedCount++;
        second.Sensed += (_, _) => raisedCount++;

        // Act
        door.Opened = true;

        // Assert
        Assert.AreEqual(expectedRaisedCount, raisedCount);
    }
}
