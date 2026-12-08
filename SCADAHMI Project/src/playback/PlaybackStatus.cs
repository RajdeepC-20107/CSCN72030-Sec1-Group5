namespace SCADAHMI_Project;

/// <summary>
/// The outcome of a playback request. Only <see cref="Ok"/> means the
/// request did what was asked.
/// </summary>
public enum PlaybackStatus
{
    /// <summary>The request was carried out (and confirmed where it can be).</summary>
    Ok,

    /// <summary>
    /// This computer cannot be controlled directly: it is not macOS, or the
    /// macOS version blocks direct MediaRemote access (15.4 and later).
    /// </summary>
    Unsupported,

    /// <summary>The native library or one of its MediaRemote symbols could not be loaded.</summary>
    Unavailable,

    /// <summary>No app is registered as the now-playing app.</summary>
    NoPlayer,

    /// <summary>MediaRemote did not answer in time.</summary>
    Timeout,

    /// <summary>The command was sent, but the player did not reach the expected state.</summary>
    NotConfirmed,

    /// <summary>The request itself was invalid (for example a negative seek position).</summary>
    InvalidArgument,

    /// <summary>No playback device with the given GUID is registered.</summary>
    DeviceNotFound,

    /// <summary>Anything else that went wrong.</summary>
    Failed
}
