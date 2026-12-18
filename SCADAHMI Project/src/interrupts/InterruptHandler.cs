namespace SCADAHMI_Project;

/// <summary>
/// Outcome of adding an important number.
/// </summary>
public enum AddNumberResult
{
    Added,
    Duplicate,
    Invalid
}

/// <summary>
/// Holds the interrupt settings and the active call, and decides from the
/// device statuses in the registry whether playback must be interrupted.
/// <para>
/// A call interrupts only when No Interrupt is off, the Incoming call rule
/// is on and the caller is on the important numbers list. Device faults
/// interrupt once the number of unhealthy devices reaches the threshold,
/// and No Interrupt does not silence them.
/// </para>
/// <para>
/// A call that interrupts also ends the show through ShowState, so the lights
/// follow it back up and playback has to be started again once the call is over.
/// </para>
/// </summary>
public sealed class InterruptHandler
{
    public const int DefaultFaultThreshold = 2;
    public const int MinFaultThreshold = 1;
    public const int MaxFaultThreshold = 10;
    public const int MinDigits = 7;
    public const int MaxDigits = 15;

    private readonly Lock gate = new();
    private readonly ShowState show;
    private readonly List<string> importantNumbers = [];
    private bool noInterrupt;
    private bool callRuleEnabled = true;
    private int faultThreshold = DefaultFaultThreshold;
    private string? activeCaller;

    /// <summary>
    /// Creates a handler that ends the shared show when a call interrupts.
    /// </summary>
    public InterruptHandler() : this(ShowState.Instance)
    {
    }

    /// <summary>
    /// Creates a handler that ends the given show when a call interrupts.
    /// </summary>
    /// <param name="show">The show to end when an important call arrives.</param>
    public InterruptHandler(ShowState show)
    {
        this.show = show;
    }

    /// <summary>
    /// Raised after any change to the settings or the active call.
    /// Device status changes are not announced here; poll Evaluate for those.
    /// </summary>
    public event EventHandler? SettingsChanged;

    /// <summary>
    /// The important numbers, in the order they were added.
    /// </summary>
    public IReadOnlyList<string> ImportantNumbers
    {
        get { lock (gate) { return importantNumbers.ToList(); } }
    }

    /// <summary>
    /// Whether the Incoming call rule is on.
    /// </summary>
    public bool CallRuleEnabled
    {
        get { lock (gate) { return callRuleEnabled; } }
    }

    /// <summary>
    /// Turns No Interrupt on or off.
    /// </summary>
    /// <param name="value"></param>
    public void SetNoInterrupt(bool value)
    {
        lock (gate)
        {
            noInterrupt = value;
        }

        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Turns the Incoming call rule on or off.
    /// </summary>
    /// <param name="value"></param>
    public void SetCallRule(bool value)
    {
        lock (gate)
        {
            callRuleEnabled = value;
        }

        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Sets how many unhealthy devices pause playback.
    /// </summary>
    /// <param name="value"></param>
    /// <returns>False, and no change, when the value is outside 1 to 10.</returns>
    public bool SetFaultThreshold(int value)
    {
        if(value is < MinFaultThreshold or > MaxFaultThreshold)
        {
            return false;
        }

        lock (gate)
        {
            faultThreshold = value;
        }

        SettingsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Adds a phone number to the important numbers.
    /// Spaces, dashes and brackets are ignored, and the digits must number 7 to 15.
    /// </summary>
    /// <param name="number"></param>
    public AddNumberResult AddNumber(string number)
    {
        string normalized = Normalize(number);

        if(normalized.Length is < MinDigits or > MaxDigits)
        {
            return AddNumberResult.Invalid;
        }

        lock (gate)
        {
            if(importantNumbers.Contains(normalized))
            {
                return AddNumberResult.Duplicate;
            }

            importantNumbers.Add(normalized);
        }

        SettingsChanged?.Invoke(this, EventArgs.Empty);
        return AddNumberResult.Added;
    }

    /// <summary>
    /// Removes a phone number from the important numbers.
    /// </summary>
    /// <param name="number"></param>
    /// <returns>True when the number was on the list.</returns>
    public bool RemoveNumber(string number)
    {
        bool removed;

        lock (gate)
        {
            removed = importantNumbers.Remove(Normalize(number));
        }

        if(removed)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        return removed;
    }

    /// <summary>
    /// Reports an incoming call.
    /// </summary>
    /// <param name="number"></param>
    /// <returns>
    /// True when the call interrupts playback, which also ends a show that is playing.
    /// False when it is ignored because No Interrupt is on, the rule is off, or the
    /// caller is not important.
    /// </returns>
    public bool ReceiveCall(string number)
    {
        string normalized = Normalize(number);
        bool interrupts;

        lock (gate)
        {
            interrupts = !noInterrupt
                && callRuleEnabled
                && importantNumbers.Contains(normalized);

            if(interrupts)
            {
                activeCaller = normalized;
            }
        }

        if(interrupts)
        {
            // Ended handlers take other locks, so the show is ended outside the gate.
            show.End();
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        return interrupts;
    }

    /// <summary>
    /// Ends the active call, so playback can resume.
    /// </summary>
    public void EndCall()
    {
        bool hadCall;

        lock (gate)
        {
            hadCall = activeCaller is not null;
            activeCaller = null;
        }

        if(hadCall)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Works out the interrupt state from the settings, the active call and
    /// the latest status of every data-file device in the registry.
    /// </summary>
    /// <param name="registry"></param>
    public InterruptState Evaluate(DeviceRegistry registry)
    {
        List<DeviceFaultInfo> faults = registry
            .GetDevicesOfType<DataFileDevice>()
            .Where(d => d.Status != DeviceStatus.Ok)
            .OrderBy(d => d.Name)
            .Select(d => new DeviceFaultInfo(d.Guid, d.Name, d.Status))
            .ToList();

        lock (gate)
        {
            bool callInterrupts = activeCaller is not null && !noInterrupt;
            bool faultsInterrupt = faults.Count >= faultThreshold;

            return new InterruptState(
                callInterrupts || faultsInterrupt,
                noInterrupt,
                callInterrupts ? activeCaller : null,
                callInterrupts,
                faultsInterrupt,
                faultThreshold,
                faults
            );
        }
    }

    private static string Normalize(string? number) =>
        new((number ?? string.Empty).Where(char.IsDigit).ToArray());
}