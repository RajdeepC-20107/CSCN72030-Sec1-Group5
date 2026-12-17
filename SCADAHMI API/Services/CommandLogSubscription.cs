using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Subscribes the event log to <see cref="CommandBus.CommandExecuted"/> for the
/// lifetime of the host. Keeping this disposable means test hosts and restarts
/// do not leave stale handlers attached to a shared bus.
/// </summary>
public sealed class CommandLogSubscription : IDisposable
{
    private readonly CommandBus bus;
    private readonly EventHandler<CommandExecutedEventArgs> handler;

    /// <summary>
    /// Subscribes immediately, so resolving the service is enough to enable logging.
    /// </summary>
    /// <param name="bus">The command bus to observe.</param>
    /// <param name="eventLog">Writes each executed command to the command log.</param>
    public CommandLogSubscription(CommandBus bus, EventLogService eventLog)
    {
        this.bus = bus;
        handler = (_, executed) => eventLog.EnqueueCommand(executed);
        bus.CommandExecuted += handler;
    }

    /// <summary>
    /// Stops forwarding executed commands to the log.
    /// </summary>
    public void Dispose() => bus.CommandExecuted -= handler;
}
