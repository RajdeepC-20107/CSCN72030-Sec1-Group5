namespace SCADAHMI_Project;

/// <summary>
/// A point in the theatre in three dimensions. The units are up to the
/// caller, as long as they stay the same across a theatre.
/// </summary>
/// <param name="X">Left to right.</param>
/// <param name="Y">Front to back.</param>
/// <param name="Z">Floor to ceiling.</param>
public readonly record struct Position3D(double X, double Y, double Z);
