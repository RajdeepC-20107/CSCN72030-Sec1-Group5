namespace SCADAHMI_Project;

/// <summary>
/// Where a speaker sits in the theatre, where its sound is aimed, and the
/// bundled data file that simulates it.
/// </summary>
/// <param name="Name">A short name for the layout, for example "Center".</param>
/// <param name="Position">Where the speaker is.</param>
/// <param name="Focus">The point the speaker's volume is focused on.</param>
/// <param name="DataFileName">The bundled data file for this speaker.</param>
public sealed record SpeakerPlacement(string Name, Position3D Position, Position3D Focus, string DataFileName);

/// <summary>
/// The standard speaker layout of the theatre. The seats sit in a row along X
/// at Y = 0 and Z = 0, and a lower Y is closer to the screen. By default every
/// speaker is aimed at the middle of that row.
/// </summary>
public static class SpeakerPlacements
{
    private static readonly Position3D MiddleOfSeats = new(1.5, 0, 0);

    /// <summary>The front left speaker group.</summary>
    public static SpeakerPlacement FrontLeft { get; } =
        new("FrontLeft", new Position3D(-1, -5, 1.5), MiddleOfSeats, "speaker_front_left.csv");

    /// <summary>The center speaker group.</summary>
    public static SpeakerPlacement Center { get; } =
        new("Center", new Position3D(1.5, -5, 1.5), MiddleOfSeats, "speaker_center.csv");

    /// <summary>The surround speaker group.</summary>
    public static SpeakerPlacement Surround { get; } =
        new("Surround", new Position3D(-1, 0, 1.5), MiddleOfSeats, "speaker_surround.csv");

    /// <summary>The rear speaker group.</summary>
    public static SpeakerPlacement Rear { get; } =
        new("Rear", new Position3D(1.5, 3, 1.5), MiddleOfSeats, "speaker_rear.csv");

    /// <summary>Every standard placement.</summary>
    public static IReadOnlyList<SpeakerPlacement> All { get; } = [FrontLeft, Center, Surround, Rear];

    /// <summary>
    /// Finds a standard placement by name, ignoring case.
    /// </summary>
    /// <param name="name">The name, for example "Center".</param>
    /// <param name="placement">The placement when found.</param>
    /// <returns>True when a placement with that name exists.</returns>
    public static bool TryGetByName(string? name, out SpeakerPlacement placement)
    {
        SpeakerPlacement? found = All.FirstOrDefault(
            p => string.Equals(p.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
        placement = found ?? FrontLeft;
        return found is not null;
    }
}
