namespace SCADAHMI_Project;

/// <summary>
/// Locations of the bundled simulated data files. The files live in
/// <c>SCADAHMI Project/data</c> and are copied next to the build output.
/// </summary>
public static class DataFilePaths
{
    /// <summary>
    /// The folder the bundled data files are copied to.
    /// </summary>
    public static string DataFolder { get; } =
        Path.Combine(AppContext.BaseDirectory, "data");

    public static string Lights => For("lights.csv");
    public static string Projector => For("projector.csv");
    public static string AirConditioner => For("ac.csv");
    public static string MotionSensor => For("motion_sensor.csv");

    /// <summary>
    /// Gets the bundled data file of a speaker group.
    /// </summary>
    /// <param name="position"></param>
    /// <returns>The full path of that speaker group's data file.</returns>
    public static string StereoSpeaker(SpeakerPosition position) => position switch
    {
        SpeakerPosition.FrontLeft => For("speaker_front_left.csv"),
        SpeakerPosition.Center => For("speaker_center.csv"),
        SpeakerPosition.Surround => For("speaker_surround.csv"),
        SpeakerPosition.Rear => For("speaker_rear.csv"),
        _ => throw new ArgumentOutOfRangeException(nameof(position))
    };

    /// <summary>
    /// Gets the full path of a bundled data file by its file name.
    /// </summary>
    /// <param name="fileName"></param>
    public static string For(string fileName) => Path.Combine(DataFolder, fileName);
}
