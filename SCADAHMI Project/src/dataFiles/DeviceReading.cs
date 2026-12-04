namespace SCADAHMI_Project;

/// <summary>
/// The data structure passed from a device to the Hub and on to the HMI
/// (REQ-SYS-050). One reading corresponds to one line of the device's
/// data file: <c>Timestamp,Value,Unit,Status</c>.
/// </summary>
/// <param name="DeviceGuid">Guid of the device that produced the reading.</param>
/// <param name="Timestamp">Timestamp of the sample (from the data file).</param>
/// <param name="Value">The sampled value. 0 for a Fault reading.</param>
/// <param name="Unit">Unit of the value, e.g. "%", "C", "seats".</param>
/// <param name="Status">Health of the device at the time of the sample.</param>
/// <param name="Detail">Human-readable reason, filled in for Fault readings.</param>
public sealed record DeviceReading(
    Guid DeviceGuid,
    DateTime Timestamp,
    double Value,
    string Unit,
    DeviceStatus Status,
    string? Detail = null
)
{
    /// <summary>
    /// Builds the reading a device reports when it cannot produce a sample.
    /// </summary>
    /// <param name="deviceGuid"></param>
    /// <param name="detail"></param>
    /// <returns>A reading with status Fault and a value of 0.</returns>
    public static DeviceReading Fault(Guid deviceGuid, string detail) =>
        new(deviceGuid, DateTime.Now, 0, string.Empty, DeviceStatus.Fault, detail);
}
