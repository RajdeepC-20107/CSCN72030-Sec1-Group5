using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Factory for motion-senseable state DTOs.
/// </summary>
public static class MotionSenseableStateDtoFactory
{
    /// <summary>
    /// Maps a motion-senseable object to its wire DTO.
    /// </summary>
    /// <param name="senseable">The object to map.</param>
    /// <returns>The DTO matching the object type.</returns>
    /// <exception cref="NotSupportedException">Thrown when the object has no wire type.</exception>
    public static MotionSenseableStateDto Create(IMotionSenseable senseable) => senseable switch
    {
        Seat seat => new SeatStateDto(seat),
        EntranceDoor door => new EntranceDoorStateDto(door),
        _ => throw new NotSupportedException($"No wire type for {senseable.GetType().Name}.")
    };
}
