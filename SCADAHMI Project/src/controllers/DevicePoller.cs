namespace SCADAHMI_Project;

/// <summary>
/// Polls every data-file device at a fixed interval. Polling is an internal
/// process, not a command: it runs directly under the shared
/// <see cref="DeviceGate"/> and never publishes to the <see cref="CommandBus"/>.
/// Each poll that reads at least one device bumps the registry version, which
/// pushes the new readings to the Hub through DeviceRegistry.Changed.
/// </summary>
public sealed class DevicePoller : IDisposable
{
    /// <summary>
    /// The interval used by <see cref="Start()"/>. It matches the one-second
    /// timestamps in the bundled data files, so a full file is replayed in
    /// real time.
    /// </summary>
    public static TimeSpan DefaultInterval { get; } = TimeSpan.FromSeconds(1);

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
        List<DeviceReading> readings = [];

        lock (DeviceGate.Gate)
        {
            // Ordered so every poll visits the devices in the same order.
            IEnumerable<DataFileDevice> devices = registry
                .GetDevicesOfType<DataFileDevice>()
                .OrderBy(d => d.Guid);

            foreach(DataFileDevice device in devices)
            {
                DeviceReading reading;

                try
                {
                    reading = device.Read();
                }
                catch (Exception e)
                {
                    // Read should never throw, but one bad device must
                    // never take the others down with it (NFR-006).
                    reading = DeviceReading.Fault(device.Guid, e.Message);
                }

                readings.Add(reading);
            }

            // A poll with no data-file devices changes nothing.
            if(readings.Count > 0)
            {
                registry.MarkChanged();
            }
        }

        return readings;
    }

    /// <summary>
    /// Starts polling at <see cref="DefaultInterval"/>.
    /// </summary>
    public void Start() => Start(DefaultInterval);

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
