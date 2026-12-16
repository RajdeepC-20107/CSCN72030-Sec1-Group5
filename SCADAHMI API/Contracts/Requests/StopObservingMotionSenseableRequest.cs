namespace SCADAHMI_API.Contracts.Requests;

public sealed record StopObservingMotionSenseableRequest(string RequestId, Guid SensorGuid, Guid SenseableGuid) : ApiRequest(RequestId);
