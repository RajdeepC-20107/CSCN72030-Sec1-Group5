namespace SCADAHMI_Project;

/// <summary>
/// The lock shared by <see cref="CommandBus"/> and <see cref="DevicePoller"/>.
/// Commands and polls both change device state, so they must not interleave.
/// <para>
/// Polling is an internal process, not a command; it uses this gate without
/// going through the bus or raising <see cref="CommandBus.CommandExecuted"/>.
/// The lock lives here rather than in the bus so a future asynchronous bus
/// does not make the poll part of its critical section.
/// </para>
/// </summary>
internal static class DeviceGate
{
    /// <summary>
    /// Held while a command executes and while a poll reads every device.
    /// </summary>
    internal static readonly Lock Gate = new();
}
