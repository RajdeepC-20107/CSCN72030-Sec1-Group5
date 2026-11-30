using System.Threading.Channels;
using SCADAHMI_API.Data;

namespace SCADAHMI_API.Services;

/// <summary>
/// A queued event log entry. Exactly one of the two properties is set.
/// </summary>
/// <param name="ApiEvent">The API request/response row, if this entry came from an endpoint.</param>
/// <param name="CommandEvent">The command execution row, if this entry came from the command bus.</param>
public sealed record EventLogEntry(
    ApiEvent? ApiEvent,
    CommandEvent? CommandEvent
);

/// <summary>
/// In-memory hand-off between the code that produces log entries and the
/// background worker that writes them to SQLite.
/// </summary>
public sealed class EventLogQueue
{
    private readonly Channel<EventLogEntry> channel =
        Channel.CreateUnbounded<EventLogEntry>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    /// <summary>
    /// Adds an entry to the queue without blocking.
    /// </summary>
    /// <param name="entry"></param>
    /// <returns>True if the entry was queued; false if the queue is closed.</returns>
    public bool TryWrite(EventLogEntry entry) => channel.Writer.TryWrite(entry);

    /// <summary>
    /// Removes the next queued entry without blocking. Intended for tests and
    /// diagnostics; the background worker uses <see cref="ReadAllAsync"/>.
    /// </summary>
    /// <param name="entry">The next entry, or null when the queue is empty.</param>
    /// <returns>True if an entry was read.</returns>
    public bool TryRead(out EventLogEntry? entry) => channel.Reader.TryRead(out entry);

    /// <summary>
    /// Marks the queue as closed. Later writes are rejected and readers finish
    /// once the remaining entries are drained.
    /// </summary>
    public void Complete() => channel.Writer.TryComplete();

    /// <summary>
    /// Streams queued entries until the worker is cancelled.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public IAsyncEnumerable<EventLogEntry> ReadAllAsync(CancellationToken cancellationToken) =>
        channel.Reader.ReadAllAsync(cancellationToken);
}
