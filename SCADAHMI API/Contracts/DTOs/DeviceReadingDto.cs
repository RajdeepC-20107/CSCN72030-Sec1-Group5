using SCADAHMI_Project;

namespace SCADAHMI_API.Contracts.DTOs;

/// <summary>
/// Data transfer object for one DeviceReading (one line of a device's data file).
/// </summary>
/// <param name="Timestamp"></param>
/// <param name="Value"></param>
/// <param name="Unit"></param>
/// <param name="Status">"Ok", "Fault", "NoPower" or "Disconnected".</param>
/// <param name="Detail">Why the device faulted, if it did.</param>
public record DeviceReadingDto(
    DateTime Timestamp,
    double Value,
    string Unit,
    string Status,
    string? Detail
)
{
    /// <summary>
    /// Maps a reading to its DTO, or null when there is no reading yet.
    /// </summary>
    /// <param name="reading"></param>
    public static DeviceReadingDto? From(DeviceReading? reading) => reading is null
        ? null
        : new(reading.Timestamp, reading.Value, reading.Unit,
            reading.Status.ToString(), reading.Detail);
}
