namespace SCADAHMI_Project;

/// <summary>
/// The automatic lights (US-9, FR-008). The lights dim when the show starts
/// and rise when someone moves while it plays.
/// <para>
/// The rules only act when an event happens: the show starting, or the seat
/// sensor reporting a change. A level the operator sets by hand is left
/// alone in between, so it holds until the next event.
/// </para>
/// <para>
/// Movement means the set of occupied seats changed since the last
/// observation. Call <see cref="Observe"/> after every poll.
/// </para>
/// </summary>
public sealed class LightingAutomation
{
    /// <summary>
    /// The level the lights are dimmed to when the show starts, in percent.
    /// </summary>
    public const double DimLevel = 15;

    /// <summary>
    /// The level the lights rise to when someone moves during the show, in percent.
    /// </summary>
    public const double MotionLevel = 60;

    private readonly DeviceRegistry registry;
    private readonly Lock gate = new();
    private bool showPlaying;
    private string? lastSeats;

    /// <param name="registry">Defaults to DeviceRegistry.Instance.</param>
    public LightingAutomation(DeviceRegistry? registry = null)
    {
        this.registry = registry ?? DeviceRegistry.Instance;
    }

    /// <summary>
    /// Whether the show is playing.
    /// </summary>
    public bool ShowPlaying
    {
        get { lock (gate) { return showPlaying; } }
    }

    /// <summary>
    /// Starts the show and dims the lights to <see cref="DimLevel"/>.
    /// A light that is already dimmer is left as it is.
    /// Starting a show that is already playing does nothing.
    /// </summary>
    /// <returns>False when the show was already playing.</returns>
    public bool StartShow()
    {
        lock (gate)
        {
            if(showPlaying)
            {
                return false;
            }

            showPlaying = true;
            // Movement from before the show must not count as movement during it.
            lastSeats = CurrentSeats();
            SetLights(level => Math.Min(level, DimLevel));
            return true;
        }
    }

    /// <summary>
    /// Ends the show. The lights stay where they are.
    /// </summary>
    /// <returns>False when no show was playing.</returns>
    public bool EndShow()
    {
        lock (gate)
        {
            if(!showPlaying)
            {
                return false;
            }

            showPlaying = false;
            return true;
        }
    }

    /// <summary>
    /// Looks at the seat sensors. When the occupied seats changed while the
    /// show plays, the lights rise to <see cref="MotionLevel"/>. A light that
    /// is already brighter is left as it is.
    /// </summary>
    /// <returns>True when the lights were raised.</returns>
    public bool Observe()
    {
        lock (gate)
        {
            string seats = CurrentSeats();
            bool moved = lastSeats is not null && seats != lastSeats;
            lastSeats = seats;

            if(!showPlaying || !moved)
            {
                return false;
            }

            SetLights(level => Math.Max(level, MotionLevel));
            return true;
        }
    }

    /// <summary>
    /// The occupied seats of every seat sensor, as text so two readings compare easily.
    /// </summary>
    private string CurrentSeats() =>
        string.Join(
            ";",
            registry.GetDevicesOfType<MotionSensor>()
                .OrderBy(sensor => sensor.Guid)
                .Select(sensor => string.Join(",", sensor.OccupiedSeats))
        );

    private void SetLights(Func<double, double> next)
    {
        List<(Lights, double)> changes = registry.GetDevicesOfType<Lights>()
            .Select(light => (light, next(light.TargetBrightness)))
            .ToList();

        if(changes.Count > 0)
        {
            LightsManager.SetBrightness(changes, registry);
        }
    }
}
