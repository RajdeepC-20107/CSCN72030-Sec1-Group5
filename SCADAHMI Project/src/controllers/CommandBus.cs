using System;

namespace SCADAHMI_Project;

/// <summary>
/// Class that controls the publishing and 
/// processing of commands.
/// </summary>
public sealed class CommandBus
{
    /// <summary>Default process-wide command bus.</summary>
    public static CommandBus Instance { get; } = new();

    /// <summary>Publishes a device command on the default bus.</summary>
    public static void Publish<TCommand, TCommandArgs>(TCommand command, TCommandArgs commandArgs, DeviceRegistry registry)
        where TCommandArgs : CommandArgs
        where TCommand : IDeviceCommand<TCommandArgs>
        => Instance.PublishCommand(command, commandArgs, registry);

    /// <summary>Publishes a motion-senseable command on the default bus.</summary>
    public static void Publish<TCommand, TCommandArgs>(TCommand command, TCommandArgs commandArgs, MotionSenseableRegistry registry, DeviceRegistry? deviceRegistry = null)
        where TCommandArgs : CommandArgs
        where TCommand : IMotionSenseableCommand<TCommandArgs>
        => Instance.PublishCommand(command, commandArgs, registry, deviceRegistry);

    /// <summary>
    /// The message/command bus. Stores commands and
    /// their associated arguments to be processed.
    /// </summary>
    private readonly Queue<(ICommand, CommandArgs)> messageBus = [];

    /// <summary>
    /// Raised after every published command finishes, even when it changed nothing.
    /// Carries the command, its arguments, the registry, and the revision after
    /// execution. Polling is an internal process and does not raise this event.
    /// SignalR broadcasts use DeviceRegistry.Changed instead, so this is for
    /// observers such as logging or tests.
    /// </summary>
    public event EventHandler<CommandExecutedEventArgs>? CommandExecuted;

    /// <summary>
    /// Allows the publishing of commands that will eventually 
    /// execute asynchronously (hopefully).
    /// </summary>
    public void PublishCommand<TCommand, TCommandArgs>(
        TCommand command,
        TCommandArgs commandArgs,
        DeviceRegistry registry
    )
        where TCommandArgs : CommandArgs
        where TCommand : IDeviceCommand<TCommandArgs>
    {
        lock (DeviceGate.Gate)
        {
            messageBus.Enqueue((command, commandArgs));
            (TCommand, TCommandArgs) poppedCommand = ((TCommand, TCommandArgs))messageBus.Dequeue();
            bool versionChange = poppedCommand.Item1.Execute(registry, poppedCommand.Item2);
            int version = versionChange ? registry.MarkChanged() : registry.Version;

            CommandExecuted?.Invoke(
                null,
                new CommandExecutedEventArgs(
                    poppedCommand.Item1, 
                    poppedCommand.Item2, 
                    registry, 
                    version,
                    versionChange
                )
            );
        }
    }

    /// <summary>
    /// Publishes a command that acts on motion-senseable objects.
    /// </summary>
    public void PublishCommand<TCommand, TCommandArgs>(
        TCommand command,
        TCommandArgs commandArgs,
        MotionSenseableRegistry registry,
        DeviceRegistry? deviceRegistry = null
    )
        where TCommandArgs : CommandArgs
        where TCommand : IMotionSenseableCommand<TCommandArgs>
    {
        deviceRegistry ??= DeviceRegistry.Instance;

        lock (DeviceGate.Gate)
        {
            messageBus.Enqueue((command, commandArgs));
            (TCommand, TCommandArgs) poppedCommand = ((TCommand, TCommandArgs))messageBus.Dequeue();
            bool versionChange = poppedCommand.Item1.Execute(registry, poppedCommand.Item2);
            int version = versionChange ? registry.MarkChanged() : registry.Version;

            CommandExecuted?.Invoke(
                null,
                new CommandExecutedEventArgs(
                    poppedCommand.Item1,
                    poppedCommand.Item2,
                    deviceRegistry,
                    version,
                    versionChange
                )
            );
        }
    }
}
