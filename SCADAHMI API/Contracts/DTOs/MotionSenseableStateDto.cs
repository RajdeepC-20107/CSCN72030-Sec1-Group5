using System.Text.Json.Serialization;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Base DTO for non-device objects that motion sensors can observe.
/// </summary>
/// <param name="Guid">The unique identifier of the object.</param>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(SeatStateDto), "seat")]
[JsonDerivedType(typeof(EntranceDoorStateDto), "entranceDoor")]
public abstract record MotionSenseableStateDto(Guid Guid);
