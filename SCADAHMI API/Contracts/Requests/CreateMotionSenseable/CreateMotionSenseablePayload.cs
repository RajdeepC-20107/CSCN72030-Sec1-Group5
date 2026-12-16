using System.Text.Json.Serialization;

namespace SCADAHMI_API.Contracts.Requests.CreateMotionSenseable;

/// <summary>
/// Abstract record representing a payload for motion-senseable creation requests.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CreateSeatPayload), "seat")]
[JsonDerivedType(typeof(CreateEntranceDoorPayload), "entranceDoor")]
public abstract record CreateMotionSenseablePayload;
