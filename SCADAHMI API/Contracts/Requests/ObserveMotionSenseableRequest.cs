namespace SCADAHMI_API.Contracts.Requests;

public sealed record ObserveMotionSenseableRequest(string RequestId, Guid SensorGuid, Guid SenseableGuid) : ApiRequest(RequestId);
