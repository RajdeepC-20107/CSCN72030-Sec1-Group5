namespace SCADAHMI_Project;

/// <summary>
/// Health of a device as carried in every <see cref="DeviceReading"/>.
/// Fault, NoPower and Disconnected all count toward the fault threshold.
/// </summary>
public enum DeviceStatus
{
    /// <summary>
    /// The device produced a valid sample.
    /// </summary>
    Ok,

    /// <summary>
    /// The data file is missing or corrupt, or the device failed while reading.
    /// </summary>
    Fault,

    /// <summary>
    /// The data file says the device has lost power.
    /// </summary>
    NoPower,

    /// <summary>
    /// The data file says the device has dropped off the network.
    /// </summary>
    Disconnected
}
