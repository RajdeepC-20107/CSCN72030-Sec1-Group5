using Microsoft.AspNetCore.SignalR;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Hubs;
using SCADAHMI_API.Hubs;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Bridges registry changes to SignalR clients.
/// </summary>
public sealed class DeviceStateNotifier(
    IHubContext<ScadaHub, IDeviceClient> hubs,
    SharedRegistry registry,
    ILogger<DeviceStateNotifier> logger)
{
    /// <summary>
    /// Monotonic snapshot revision for the combined state snapshot.
    /// </summary>
    public int Version => registry.Version;

    /// <summary>
    /// Builds a snapshot and pushes it to every connected client.
    /// Broadcast errors are logged rather than thrown.
    /// </summary>
    public async Task PublishAsync(
        DeviceRegistry deviceRegistry,
        MotionSenseableRegistry motionSenseableRegistry,
        int version)
    {
        try
        {
            DeviceSnapshotDto snapshot = DeviceSnapshotFactory.Create(deviceRegistry, motionSenseableRegistry, version);
            await hubs.Clients.All.DevicesChanged(snapshot);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not broadcast the state change.");
        }
    }
}
