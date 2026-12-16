namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// A versioned snapshot of SCADA state. Used by both the poll endpoint
/// and the SignalR "devicesChanged" event.
/// The name and devicesChanged method are kept for client compatibility;
/// motion-senseable objects are included as an additive field.
/// </summary>
public sealed record DeviceSnapshotDto(
    int Version,
    IReadOnlyList<DeviceStateDto> Devices,
    IReadOnlyList<MotionSenseableStateDto> MotionSenseables
);
