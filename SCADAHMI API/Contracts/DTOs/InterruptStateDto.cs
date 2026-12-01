using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// One unhealthy device, named so the HMI banner can say which one (UR-004).
/// </summary>
/// <param name="DeviceGuid"></param>
/// <param name="DeviceName"></param>
/// <param name="Status">"Fault", "NoPower" or "Disconnected".</param>
public sealed record DeviceFaultDto(
    Guid DeviceGuid,
    string DeviceName,
    string Status
);

/// <summary>
/// Transport form of <see cref="InterruptState"/>, plus the settings the
/// HMI needs to show (No Interrupt on or off, the important numbers).
/// </summary>
public sealed record InterruptStateDto(
    bool Interrupted,
    bool NoInterrupt,
    string? ActiveCaller,
    bool CallInterrupts,
    bool FaultsInterrupt,
    int FaultThreshold,
    bool CallRuleEnabled,
    IReadOnlyList<string> ImportantNumbers,
    IReadOnlyList<DeviceFaultDto> Faults
)
{
    /// <summary>
    /// Builds the DTO for the handler's current state.
    /// </summary>
    /// <param name="handler"></param>
    /// <param name="registry"></param>
    public static InterruptStateDto Create(InterruptHandler handler, DeviceRegistry registry)
    {
        InterruptState state = handler.Evaluate(registry);

        return new InterruptStateDto(
            state.Interrupted,
            state.NoInterrupt,
            state.ActiveCaller,
            state.CallInterrupts,
            state.FaultsInterrupt,
            state.FaultThreshold,
            handler.CallRuleEnabled,
            handler.ImportantNumbers,
            state.Faults
                .Select(f => new DeviceFaultDto(f.DeviceGuid, f.DeviceName, f.Status.ToString()))
                .ToList()
        );
    }
}
