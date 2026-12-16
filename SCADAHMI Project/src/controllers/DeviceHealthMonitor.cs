namespace SCADAHMI_Project;

/// <summary>
/// Evaluates health of polled data-file devices and applies show safety rules.
/// </summary>
public static class DeviceHealthMonitor
{
    /// <summary>
    /// Stops a playing show when 50% or more of registered data-file devices are unhealthy.
    /// Unhealthy statuses are Fault, NoPower, and Disconnected.
    /// </summary>
    public static bool StopShowIfMajorityUnhealthy(
        DeviceRegistry? registry = null,
        ShowState? show = null)
    {
        registry ??= DeviceRegistry.Instance;
        show ??= ShowState.Instance;

        if (!show.Playing)
        {
            return false;
        }

        IReadOnlyList<DataFileDevice> devices = registry.GetDevicesOfType<DataFileDevice>();
        if (devices.Count == 0)
        {
            return false;
        }

        int unhealthy = devices.Count(device => IsUnhealthy(device.Status));
        bool majorityUnhealthy = unhealthy * 2 >= devices.Count;
        if (!majorityUnhealthy)
        {
            return false;
        }

        return show.End();
    }

    private static bool IsUnhealthy(DeviceStatus status) =>
        status is DeviceStatus.Fault or DeviceStatus.NoPower or DeviceStatus.Disconnected;
}
