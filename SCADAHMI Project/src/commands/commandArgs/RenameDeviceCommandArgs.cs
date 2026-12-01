namespace SCADAHMI_Project;

/// <summary>
/// Command arguments for renaming a device.
/// </summary>
public record RenameDeviceCommandArgs(
    Dictionary<Guid, string> DeviceNames
) : CommandArgs;
