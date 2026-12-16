namespace SCADAHMI_Project;

/// <summary>
/// The interface used to define commands for motion-senseable objects.
/// </summary>
/// <typeparam name="TCommandArgs">The argument type the command accepts.</typeparam>
public interface IMotionSenseableCommand<TCommandArgs> : ICommand
    where TCommandArgs : CommandArgs
{
    /// <summary>
    /// Performs the command action.
    /// </summary>
    /// <param name="registry">The registry containing the objects to act on.</param>
    /// <param name="args">The command arguments.</param>
    /// <returns>True when the command changed state.</returns>
    bool Execute(MotionSenseableRegistry registry, TCommandArgs args);
}
