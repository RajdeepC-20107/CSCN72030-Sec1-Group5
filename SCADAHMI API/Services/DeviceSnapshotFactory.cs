using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Factory for state snapshot DTOs.
/// Maps domain objects to transport-neutral DTOs so domain types never
/// leak into the wire contract.
/// </summary>
public static class DeviceSnapshotFactory
{
    /// <summary>
    /// Creates a versioned snapshot of every subscribed device and motion-senseable object.
    /// </summary>
    public static DeviceSnapshotDto Create(
        DeviceRegistry deviceRegistry,
        MotionSenseableRegistry motionSenseableRegistry,
        int version) =>
        new(
            version,
            deviceRegistry.GetDevices()
                .Select(DeviceStateDtoFactory.Create)
                .ToList(),
            motionSenseableRegistry.GetAll()
                .Select(MotionSenseableStateDtoFactory.Create)
                .ToList()
        );
}
