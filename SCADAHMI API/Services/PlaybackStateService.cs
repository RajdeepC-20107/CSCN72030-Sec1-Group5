using Microsoft.AspNetCore.SignalR;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Hubs;
using SCADAHMI_API.Hubs;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Reads what the player is doing and pushes it to SignalR clients when it
/// changes. The poll endpoint and the push read through the same source, so
/// a client that misses a push still gets the same answer by polling.
/// </summary>
public sealed class PlaybackStateService(
    IPlaybackController controller,
    IHubContext<ScadaHub, IDeviceClient> hubs,
    ILogger<PlaybackStateService> logger)
{
    /// <summary>
    /// A cached read younger than this is returned without asking the player again.
    /// </summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromMilliseconds(750);

    private readonly Lock gate = new();
    private PlaybackStateDto? latest;
    private PlaybackStateDto? lastPushed;

    /// <summary>
    /// The current state, at most <see cref="MaxAge"/> old.
    /// </summary>
    public PlaybackStateDto GetState()
    {
        lock (gate)
        {
            if (latest is not null && DateTimeOffset.UtcNow - latest.CapturedAt < MaxAge)
            {
                return latest;
            }

            return ReadFresh();
        }
    }

    /// <summary>
    /// Reads the state now and pushes it to every client if it differs from
    /// what was last pushed. Errors are logged, not thrown.
    /// </summary>
    public async Task PublishIfChangedAsync()
    {
        PlaybackStateDto? toPush = null;

        try
        {
            lock (gate)
            {
                PlaybackStateDto fresh = ReadFresh();

                if (lastPushed is null || fresh.DiffersFrom(lastPushed))
                {
                    lastPushed = fresh;
                    toPush = fresh;
                }
            }

            if (toPush is not null)
            {
                await hubs.Clients.All.PlaybackChanged(toPush);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not broadcast the playback state.");
        }
    }

    /// <summary>
    /// Must be called with <see cref="gate"/> held.
    /// </summary>
    private PlaybackStateDto ReadFresh()
    {
        PlaybackResult result = controller.TryGetState(out PlaybackState state);
        latest = PlaybackStateDto.From(result, state, DateTimeOffset.UtcNow);
        return latest;
    }
}
