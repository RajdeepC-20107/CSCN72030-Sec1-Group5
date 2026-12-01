using System;

namespace SCADAHMI_API.Data;

/// <summary>
/// A command logged after the bus executed it, including commands that changed nothing.
/// </summary>
public sealed class CommandEvent
{
    /// <summary>The database key.</summary>
    public long Id { get; set; }

    /// <summary>When the command finished executing, in UTC.</summary>
    public DateTimeOffset OccurredAt { get; set; }

    /// <summary>The concrete command type, such as <c>SetLightsRGBCommand</c>.</summary>
    public string CommandType { get; set; } = "";

    /// <summary>
    /// The command's arguments as camelCase JSON. Arguments that hold devices
    /// serialize the whole device, so rows can be large.
    /// </summary>
    public string? ArgsJson { get; set; }

    /// <summary>The registry version after execution.</summary>
    public int Version { get; set; }

    /// <summary>
    /// True when the command changed something and bumped the registry version;
    /// false when it ran but had no effect.
    /// </summary>
    public bool VersionChanged { get; set; }
}
