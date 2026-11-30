namespace SCADAHMI_Project;

/// <summary>
/// Arguments for creating a Projector device object.
/// </summary>
/// <param name="DataFilePath">The data file to read. Defaults to the bundled projector.csv.</param>
public record CreateProjectorArgs(
    string? DataFilePath = null
) : CreateDeviceArgs;
