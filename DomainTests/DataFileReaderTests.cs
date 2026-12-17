namespace UnitTests;

using SCADAHMI_Project;

/// <summary>
/// Test class for the device data file reader.
/// </summary>
[TestCategory("Integration")]
[TestClass]
public sealed class DataFileReaderTests
{
    /// <summary>
    /// Device identifier attached to every reading made by these tests.
    /// </summary>
    private static readonly Guid DeviceGuid = Guid.NewGuid();

    /// <summary>
    /// Reading a valid line should carry every field of the line into the
    /// reading.
    /// </summary>
    [TestMethod]
    public void ReadingCarriesEveryFieldOfTheLine()
    {
        // Arrange
        DateTime expectedTimestamp = new(2026, 11, 16, 19, 0, 5);
        double expectedValue = 21.5;
        string expectedUnit = "C";
        DeviceStatus expectedStatus = DeviceStatus.NoPower;
        string path = DataFileTestHelper.WriteFile("2026-11-16T19:00:05,21.5,C,NoPower");
        DataFileReader reader = new(path);

        // Act
        DeviceReading reading = reader.ReadNext(DeviceGuid);

        // Assert
        Assert.AreEqual(expectedTimestamp, reading.Timestamp);
        Assert.AreEqual(expectedValue, reading.Value);
        Assert.AreEqual(expectedUnit, reading.Unit);
        Assert.AreEqual(expectedStatus, reading.Status);
    }

    /// <summary>
    /// Reading past the last line of a file should loop back to the first
    /// line.
    /// </summary>
    [TestMethod]
    public void EndOfFileLoopsBackToLineOne()
    {
        // Arrange
        int lineCount = 10;
        double expectedSecondValue = 2.5;
        string path = DataFileTestHelper.WriteFile(DataFileTestHelper.ValidLines(lineCount));
        DataFileReader reader = new(path);
        DeviceReading expectedFirst = reader.ReadNext(DeviceGuid);

        for (int i = 1; i < lineCount; i++)
        {
            reader.ReadNext(DeviceGuid);
        }

        // Act
        DeviceReading eleventh = reader.ReadNext(DeviceGuid);
        DeviceReading twelfth = reader.ReadNext(DeviceGuid);

        // Assert
        Assert.AreEqual(expectedFirst, eleventh);
        Assert.AreEqual(expectedSecondValue, twelfth.Value);
    }

    /// <summary>
    /// Reading a file with blank and comment lines should skip them and return
    /// the samples in order.
    /// </summary>
    [TestMethod]
    public void BlankAndCommentLinesAreSkipped()
    {
        // Arrange
        double[] expectedValues = [1, 2, 1];
        string path = DataFileTestHelper.WriteFile(
            "# volume samples",
            "2026-11-16T19:00:00,1,%,Ok",
            "",
            "2026-11-16T19:00:01,2,%,Ok"
        );
        DataFileReader reader = new(path);

        // Act
        double[] values =
        [
            reader.ReadNext(DeviceGuid).Value,
            reader.ReadNext(DeviceGuid).Value,
            reader.ReadNext(DeviceGuid).Value,
        ];

        // Assert
        CollectionAssert.AreEqual(expectedValues, values);
    }

    /// <summary>
    /// Reading a missing data file should throw a DataFileException.
    /// </summary>
    [TestMethod]
    public void MissingFileThrowsDataFileException()
    {
        // Arrange
        DataFileReader reader = new(DataFileTestHelper.NewPath());

        // Act
        Action read = () => reader.ReadNext(DeviceGuid);

        // Assert
        Assert.ThrowsExactly<DataFileException>(read);
    }

    /// <summary>
    /// Reading an empty data file should throw a DataFileException.
    /// </summary>
    [TestMethod]
    public void EmptyFileThrowsDataFileException()
    {
        // Arrange
        DataFileReader reader = new(DataFileTestHelper.WriteFile());

        // Act
        Action read = () => reader.ReadNext(DeviceGuid);

        // Assert
        Assert.ThrowsExactly<DataFileException>(read);
    }

    /// <summary>
    /// Reading a corrupt line should throw a DataFileException.
    /// </summary>
    [TestMethod]
    [DataRow("2026-11-16T19:00:00,40.0,%")]            // too few fields
    [DataRow("2026-11-16T19:00:00,40.0,%,Ok,extra")]   // too many fields
    [DataRow("yesterday,40.0,%,Ok")]                   // bad timestamp
    [DataRow("2026-11-16T19:00:00,loud,%,Ok")]         // bad value
    [DataRow("2026-11-16T19:00:00,NaN,%,Ok")]          // not a finite number
    [DataRow("2026-11-16T19:00:00,40.0,%,Broken")]     // unknown status
    [DataRow("2026-11-16T19:00:00,40.0,%,1")]          // status given as a number
    [DataRow("2026-11-16T19:00:00,40.0,%,")]           // empty status
    [DataRow("this is not a data line")]
    public void CorruptLineThrowsDataFileException(string corruptLine)
    {
        // Arrange: the corrupt line sits between two valid ones.
        string path = DataFileTestHelper.WriteFile(
            "2026-11-16T19:00:00,1,%,Ok",
            corruptLine,
            "2026-11-16T19:00:02,3,%,Ok"
        );
        DataFileReader reader = new(path);

        // Act
        Action read = () => reader.ReadNext(DeviceGuid);

        // Assert
        Assert.ThrowsExactly<DataFileException>(read);
    }
}
