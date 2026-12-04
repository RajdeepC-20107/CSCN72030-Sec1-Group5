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
/// When the show ends the lights go back to the level they had before it
/// started, unless the operator changed that light by hand since the
/// automatic rules last moved it.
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
    public const double DIM_LEVEL = 15;

    /// <summary>
    /// The level the lights rise to when someone moves during the show, in percent.
    /// </summary>
    public const double MOTION_LEVEL = 60;

    private readonly DeviceRegistry registry;
    private readonly Lock gate = new();
    private bool showPlaying;
    private string? lastSeats;

    /// <summary>
    /// For each light that was there when the show started: the level it had
    /// before the show, and the level the automatic rules last gave it.
    /// </summary>
    private readonly Dictionary<Guid, (double Before, double Automatic)> levels = [];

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
    /// Starts the show and dims the lights to <see cref="DIM_LEVEL"/>.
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

            levels.Clear();
            IReadOnlyList<Lights> lights = registry.GetDevicesOfType<Lights>();
            foreach(Lights light in lights)
            {
                levels[light.Guid] = (light.TargetBrightness, light.TargetBrightness);
            }

            SetLights(lights, level => Math.Min(level, DIM_LEVEL));
            RecordAutomaticLevels(lights, previous: null);
            return true;
        }
    }

    /// <summary>
    /// Ends the show. Each light goes back to the level it had before the
    /// show, unless it was changed by hand since the automatic rules last
    /// moved it, in which case it stays where it is.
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

            List<(Lights, double)> restores = registry.GetDevicesOfType<Lights>()
                .Where(light => levels.TryGetValue(light.Guid, out var seen)
                    && light.TargetBrightness == seen.Automatic)
                .Select(light => (light, levels[light.Guid].Before))
                .ToList();

            levels.Clear();

            if(restores.Count > 0)
            {
                LightsManager.SetBrightness(restores, registry);
            }

            return true;
        }
    }

    /// <summary>
    /// Looks at the seat sensors. When the occupied seats changed while the
    /// show plays, the lights rise to <see cref="MOTION_LEVEL"/>. A light that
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

            IReadOnlyList<Lights> lights = registry.GetDevicesOfType<Lights>();
            Dictionary<Guid, double> previous = lights.ToDictionary(l => l.Guid, l => l.TargetBrightness);

            SetLights(lights, level => Math.Max(level, MOTION_LEVEL));
            RecordAutomaticLevels(lights, previous);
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
                .Select(sensor => string.Join(",", sensor.OccupiedSeatNumbers))
        );

    private void SetLights(IReadOnlyList<Lights> lights, Func<double, double> next)
    {
        List<(Lights, double)> changes = lights
            .Select(light => (light, next(light.TargetBrightness)))
            .ToList();

        if(changes.Count > 0)
        {
            LightsManager.SetBrightness(changes, registry);
        }
    }

    /// <summary>
    /// Remembers the level the automatic rules just gave each light that
    /// they actually moved, so a later change by hand can be told apart.
    /// </summary>
    /// <param name="lights"></param>
    /// <param name="previous">The levels before the rules ran, or null to record every light.</param>
    private void RecordAutomaticLevels(IReadOnlyList<Lights> lights, Dictionary<Guid, double>? previous)
    {
        foreach(Lights light in lights)
        {
            if(!levels.TryGetValue(light.Guid, out var seen))
            {
                continue;
            }

            if(previous is null
                || !previous.TryGetValue(light.Guid, out double before)
                || before != light.TargetBrightness)
            {
                levels[light.Guid] = (seen.Before, light.TargetBrightness);
            }
        }
    }
}
