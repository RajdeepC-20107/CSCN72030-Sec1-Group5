using SCADAHMI_API.Contracts.Requests;

namespace SCADAHMI_API.Contracts.Requests.Command;

/// <summary>Replaces the persistent EQ profile for one detected stereo output.</summary>
public sealed record SetEqualizerRequest(string? RequestId, SetEqualizerPayload Payload) : ApiRequest(RequestId);
public sealed record SetEqualizerPayload(string? DeviceUid, IReadOnlyList<EqualizerBandPayload>? Bands);
public sealed record EqualizerBandPayload(string? Type, double FrequencyHz, double GainDb, double Q = 1.0);
