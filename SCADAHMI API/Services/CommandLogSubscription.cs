using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Subscribes the event log to <see cref="CommandBus.CommandExecuted"/> for the
/// lifetime of the host. Keeping this disposable means test hosts and restarts
/// do not leave stale handlers attached to the static bus.
/// </summary>
public sealed class CommandLogSubscription : IDisposable
{
    private readonly EventHandler<CommandExecutedEventArgs> handler;

    /// <summary>
    /// Subscribes immediately, so resolving the service is enough to enable logging.
    /// </summary>
    /// <param name="eventLog">Writes each executed command to the command log.</param>
    public CommandLogSubscription(EventLogService eventLog)
    {
        handler = (_, executed) => eventLog.EnqueueCommand(executed);
        CommandBus.CommandExecuted += handler;
    }

    /// <summary>
    /// Stops forwarding executed commands to the log.
    /// </summary>
    public void Dispose() => CommandBus.CommandExecuted -= handler;
}
