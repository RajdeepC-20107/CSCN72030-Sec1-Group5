namespace SCADAHMI_API.Services;

/// <summary>
/// Checks the player once a second and pushes any change to SignalR clients,
/// so state changes made outside the API (someone pausing the player by hand)
/// still reach them.
/// </summary>
public sealed class PlaybackStateWorker(PlaybackStateService playbackState) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let host startup finish before the first (blocking) native read.
        await Task.Yield();

        using PeriodicTimer timer = new(Interval);

        do
        {
            await playbackState.PublishIfChangedAsync();
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
