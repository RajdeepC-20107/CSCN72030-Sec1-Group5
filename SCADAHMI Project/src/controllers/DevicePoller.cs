namespace SCADAHMI_Project;

/// <summary>
/// Polls every data-file device at a fixed interval by publishing
/// <see cref="PollDevicesCommand"/> to the <see cref="CommandBus"/>.
/// Each poll that reads at least one device bumps the registry version,
/// which pushes the new readings to the Hub through DeviceRegistry.Changed.
/// </summary>
public sealed class DevicePoller : IDisposable
{
    private readonly DeviceRegistry registry;
    private readonly Lock gate = new();
    private CancellationTokenSource? cancellation;
    private Task? loop;

    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    public DevicePoller(DeviceRegistry? registry = null)
    {
        this.registry = registry ?? DeviceRegistry.Instance;
    }

    /// <summary>
    /// Whether the fixed-interval polling loop is running.
    /// </summary>
    public bool IsRunning
    {
        get { lock (gate) { return loop is not null; } }
    }

    /// <summary>
    /// Raised after every poll with the readings it produced.
    /// Runs on a background thread once Start has been called.
    /// </summary>
    public event EventHandler<IReadOnlyList<DeviceReading>>? Polled;

    /// <summary>
    /// Polls every data-file device in the registry once.
    /// </summary>
    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    /// <returns>One reading per polled device.</returns>
    public static IReadOnlyList<DeviceReading> PollOnce(DeviceRegistry? registry = null)
    {
        registry ??= DeviceRegistry.Instance;
        PollDevicesCommandArgs args = new();
        CommandBus.Publish(new PollDevicesCommand(), args, registry);
        return args.Readings;
    }

    /// <summary>
    /// Starts polling every interval on a background thread.
    /// Calling it while already running has no effect.
    /// </summary>
    /// <param name="interval"></param>
    /// <exception cref="ArgumentOutOfRangeException">The interval is not positive.</exception>
    public void Start(TimeSpan interval)
    {
        if(interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), "Interval must be positive.");
        }

        lock (gate)
        {
            if(loop is not null)
            {
                return;
            }

            cancellation = new CancellationTokenSource();
            loop = RunAsync(interval, cancellation.Token);
        }
    }

    /// <summary>
    /// Stops the polling loop and waits for the current poll to finish.
    /// </summary>
    public void Stop()
    {
        Task? running;
        CancellationTokenSource? source;

        lock (gate)
        {
            running = loop;
            source = cancellation;
            loop = null;
            cancellation = null;
        }

        if(running is null || source is null)
        {
            return;
        }

        source.Cancel();

        try
        {
            running.Wait();
        }
        catch (AggregateException)
        {
            // The loop ends by cancellation; nothing to report.
        }

        source.Dispose();
    }

    public void Dispose() => Stop();

    private async Task RunAsync(TimeSpan interval, CancellationToken token)
    {
        // PeriodicTimer never overlaps ticks, so a slow poll cannot pile up.
        using PeriodicTimer timer = new(interval);

        try
        {
            while(await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                IReadOnlyList<DeviceReading> readings =
                    await Task.Run(() => PollOnce(registry), token).ConfigureAwait(false);

                try
                {
                    Polled?.Invoke(this, readings);
                }
                catch (Exception)
                {
                    // A failing observer must not stop the polling loop.
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Stop() was called.
        }
    }
}
