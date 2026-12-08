namespace SCADAHMI_Project;

/// <summary>
/// Thrown by <see cref="DataFileReader"/> when a data file is missing,
/// unreadable, empty or contains a line that does not match the format.
/// </summary>
public sealed class DataFileException : Exception
{
    public DataFileException(string message, Exception? inner = null)
        : base(message, inner) { }
}
