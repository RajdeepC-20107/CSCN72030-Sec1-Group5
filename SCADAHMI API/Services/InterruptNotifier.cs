using Microsoft.AspNetCore.SignalR;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Hubs;
using SCADAHMI_API.Hubs;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Pushes the interrupt state to SignalR clients, but only when it differs
/// from the last one pushed, so a poll that changes nothing stays quiet.
/// </summary>
/// <param name="hubs"></param>
/// <param name="handler"></param>
/// <param name="registry"></param>
/// <param name="logger"></param>
public sealed class InterruptNotifier(
    IHubContext<ScadaHub, IDeviceClient> hubs,
    InterruptHandler handler,
    DeviceRegistry registry,
    ILogger<InterruptNotifier> logger)
{
    private readonly Lock gate = new();
    private InterruptStateDto? last;

    /// <summary>
    /// Sends the current state to every client when it has changed.
    /// Broadcast errors are logged rather than thrown.
    /// </summary>
    public async Task PublishIfChangedAsync()
    {
        try
        {
            InterruptStateDto state = InterruptStateDto.Create(handler, registry);

            lock (gate)
            {
                if(last is not null && Same(last, state))
                {
                    return;
                }

                last = state;
            }

            await hubs.Clients.All.InterruptChanged(state);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not broadcast the interrupt state.");
        }
    }

    /// <summary>
    /// The current state, for a client that has just connected.
    /// </summary>
    public InterruptStateDto Current() => InterruptStateDto.Create(handler, registry);

    private static bool Same(InterruptStateDto a, InterruptStateDto b) =>
        a.Interrupted == b.Interrupted
        && a.NoInterrupt == b.NoInterrupt
        && a.ActiveCaller == b.ActiveCaller
        && a.FaultThreshold == b.FaultThreshold
        && a.CallRuleEnabled == b.CallRuleEnabled
        && a.ImportantNumbers.SequenceEqual(b.ImportantNumbers)
        && a.Faults.SequenceEqual(b.Faults);
}
