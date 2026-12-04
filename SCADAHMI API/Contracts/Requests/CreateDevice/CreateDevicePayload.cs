using System.Text.Json.Serialization;

namespace SCADAHMI_API.Contracts.Requests.CreateDevice;

/// <summary>
/// Abstract record representing a payload for device creation requests.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CreateHelloDevicePayload), "helloDevice")]
[JsonDerivedType(typeof(CreateLightsPayload), "lights")]
[JsonDerivedType(typeof(CreateStereoSpeakerPayload), "stereoSpeaker")]
[JsonDerivedType(typeof(CreateProjectorPayload), "projector")]
[JsonDerivedType(typeof(CreateAirConditionerPayload), "airConditioner")]
[JsonDerivedType(typeof(CreateMotionSensorPayload), "motionSensor")]
public abstract record CreateDevicePayload;