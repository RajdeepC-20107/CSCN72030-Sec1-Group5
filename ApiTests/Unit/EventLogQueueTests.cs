using SCADAHMI_API.Data;
using SCADAHMI_API.Services;

namespace ApiTests.Unit;

/// <summary>
/// Test class for EventLogQueue, the channel that hands entries from the
/// request/command logging services to the background EventLogWorker.
/// Covers the round trip, closing the queue, and draining pending entries.
/// </summary>
[TestCategory("Unit")]
[TestClass]
public sealed class EventLogQueueTests
{
    /// <summary>
    /// Writing an entry and then reading it should return the same
    /// EventLogEntry instance.
    /// </summary>
    [TestMethod]
    public void TryWriteThenTryRead_RoundTripsTheEntry()
    {
        // Arrange
        EventLogQueue queue = new();
        ApiEvent apiEvent = new() { RequestId = "one", RequestType = "Test" }; //Used in assert

        // Act
        bool written = queue.TryWrite(new EventLogEntry(apiEvent, null)); //Used in assert
        bool read = queue.TryRead(out EventLogEntry? entry); //Used in assert

        // Assert
        Assert.IsTrue(written);
        Assert.IsTrue(read);
        Assert.IsNotNull(entry);
        Assert.AreSame(apiEvent, entry.ApiEvent);
    }

    /// <summary>
    /// Completing a queue should reject writes made afterwards.
    /// </summary>
    [TestMethod]
    public void Complete_RejectsLaterWrites()
    {
        // Arrange
        EventLogQueue queue = new();

        // Act
        queue.Complete();
        bool accepted = queue.TryWrite(new EventLogEntry(new ApiEvent(), null)); //Used in assert

        // Assert
        Assert.IsFalse(accepted);
    }

    /// <summary>
    /// Reading a completed queue with one pending entry should drain that
    /// entry and then finish.
    /// </summary>
    [TestMethod]
    public async Task Complete_LetsReadersDrainAndFinish()
    {
        // Arrange
        const string expectedRequestId = "one";
        EventLogQueue queue = new();
        queue.TryWrite(new EventLogEntry(new ApiEvent { RequestId = expectedRequestId }, null));

        // Act
        queue.Complete();
        List<EventLogEntry> entries = []; //Used in assert
        await foreach (EventLogEntry entry in queue.ReadAllAsync(CancellationToken.None))
        {
            entries.Add(entry);
        }

        // Assert
        Assert.HasCount(1, entries);
        Assert.AreEqual(expectedRequestId, entries[0].ApiEvent!.RequestId);
    }
}
