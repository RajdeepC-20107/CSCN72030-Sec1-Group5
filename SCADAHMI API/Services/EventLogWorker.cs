using SCADAHMI_API.Data;

namespace SCADAHMI_API.Services;

/// <summary>
/// Drains the event log queue and writes entries to SQLite. Single reader,
/// so SQLite only ever sees one writer.
/// </summary>
/// <param name="queue"></param>
/// <param name="scopes"></param>
/// <param name="logger"></param>
public sealed class EventLogWorker(
    EventLogQueue queue,
    IServiceScopeFactory scopes,
    ILogger<EventLogWorker> logger) : BackgroundService
{
    /// <summary>
    /// Writes queued entries until the application shuts down.
    /// </summary>
    /// <param name="stoppingToken"></param>
    /// <returns></returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (EventLogEntry entry in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using IServiceScope scope = scopes.CreateScope();
                AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                if (entry.ApiEvent is not null)
                {
                    db.ApiEvents.Add(entry.ApiEvent);
                }

                if (entry.CommandEvent is not null)
                {
                    db.CommandEvents.Add(entry.CommandEvent);
                }

                await db.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not save a queued event log entry.");
            }
        }
    }
}
