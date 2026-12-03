namespace SCADAHMI_Project;

// The method below is also named StereoSpeaker, so alias the nested type.
using SpeakerPosition = SCADAHMI_Project.StereoSpeaker.SpeakerPosition;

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

    /// <summary>
    /// Gets the bundled data file with the lights samples.
    /// </summary>
    public static string Lights => FindDataFile("lights.csv");

    /// <summary>
    /// Gets the bundled data file with the projector samples.
    /// </summary>
    public static string Projector => FindDataFile("projector.csv");

    /// <summary>
    /// Gets the bundled data file with the air conditioner samples.
    /// </summary>
    public static string AirConditioner => FindDataFile("ac.csv");

    /// <summary>
    /// Gets the bundled data file with the motion sensor samples.
    /// </summary>
    public static string MotionSensor => FindDataFile("motion_sensor.csv");

    /// <summary>
    /// Gets the bundled data file of a speaker group.
    /// </summary>
    /// <param name="position">The speaker group to get the file for.</param>
    /// <returns>The full path of that speaker group's data file.</returns>
    public static string StereoSpeaker(SpeakerPosition position) => position switch
    {
        SpeakerPosition.FrontLeft => FindDataFile("speaker_front_left.csv"),
        SpeakerPosition.Center => FindDataFile("speaker_center.csv"),
        SpeakerPosition.Surround => FindDataFile("speaker_surround.csv"),
        SpeakerPosition.Rear => FindDataFile("speaker_rear.csv"),
        _ => throw new ArgumentOutOfRangeException(nameof(position))
    };

    /// <summary>
    /// Gets the full path of a bundled data file by its file name.
    /// </summary>
    /// <param name="fileName">The file name, for example <c>lights.csv</c>.</param>
    /// <returns>The full path of the data file.</returns>
    public static string FindDataFile(string fileName) => Path.Combine(DataFolder, fileName);
}
