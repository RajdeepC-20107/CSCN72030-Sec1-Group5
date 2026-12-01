namespace SCADAHMI_Project;

/// <summary>
/// One device that is currently not healthy.
/// </summary>
/// <param name="DeviceGuid"></param>
/// <param name="DeviceName"></param>
/// <param name="Status">Fault, NoPower or Disconnected.</param>
public sealed record DeviceFaultInfo(
    Guid DeviceGuid,
    string DeviceName,
    DeviceStatus Status
);

/// <summary>
/// Whether playback should be interrupted right now, and why (UR-004).
/// </summary>
/// <param name="Interrupted">True when a call or the fault count interrupts playback.</param>
/// <param name="NoInterrupt">True when calls are being silenced.</param>
/// <param name="ActiveCaller">The caller who is interrupting, or null.</param>
/// <param name="CallInterrupts">True when a call is the reason (or one of them).</param>
/// <param name="FaultsInterrupt">True when the fault count has reached the threshold.</param>
/// <param name="FaultThreshold">Number of unhealthy devices that pauses playback.</param>
/// <param name="Faults">Every device that is not Ok.</param>
public sealed record InterruptState(
    bool Interrupted,
    bool NoInterrupt,
    string? ActiveCaller,
    bool CallInterrupts,
    bool FaultsInterrupt,
    int FaultThreshold,
    IReadOnlyList<DeviceFaultInfo> Faults
);
