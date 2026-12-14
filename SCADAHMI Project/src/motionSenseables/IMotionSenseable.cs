namespace SCADAHMI_Project;

/// <summary>
/// Describes a thing in the theatre that a motion sensor can observe, such as
/// a seat or the entrance door. It only describes objects, so it has no
/// functions: each implementing class holds its own observable state.
/// </summary>
public interface IMotionSenseable
{
    /// <summary>
    /// The unique identifier of the object.
    /// </summary>
    Guid Guid { get; }

    /// <summary>
    /// Raised after the observable state of the object changed, so a motion
    /// sensor can react without polling the object.
    /// </summary>
    event EventHandler? Changed;
}
