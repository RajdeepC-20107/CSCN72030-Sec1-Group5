using System.Text.Json.Serialization;

namespace SCADAHMI_API.Contracts.Requests.RemoveMotionSenseable;

/// <summary>
/// Abstract record representing a payload for motion-senseable removal requests.
/// </summary>
/// <param name="Guid">The GUID of the object to remove.</param>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(RemoveSeatPayload), "seat")]
[JsonDerivedType(typeof(RemoveEntranceDoorPayload), "entranceDoor")]
public abstract record RemoveMotionSenseablePayload(Guid Guid);
