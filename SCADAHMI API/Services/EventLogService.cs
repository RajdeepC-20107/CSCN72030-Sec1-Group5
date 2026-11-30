using System.Text.Json;
using System.Text.Json.Serialization;
using SCADAHMI_API.Contracts.Requests;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_API.Data;
using SCADAHMI_Project;

namespace SCADAHMI_API.Services;

/// <summary>
/// Builds API and command log rows and hands them to the queue. It never
/// throws, so logging cannot break a request or a command.
/// </summary>
/// <param name="queue"></param>
/// <param name="logger"></param>
public sealed class EventLogService(EventLogQueue queue, ILogger<EventLogService> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // Command arguments store tuples, whose contents are public fields.
        IncludeFields = true
    };

    /// <summary>
    /// Queues the request and response pair produced by an API endpoint.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="response"></param>
    /// <param name="statusCode"></param>
    /// <param name="version"></param>
    public void EnqueueRequest(ApiRequest request, ApiResponse response, int statusCode, int version)
    {
        try
        {
            Enqueue(new EventLogEntry(
                new ApiEvent
                {
                    RequestId = string.IsNullOrWhiteSpace(response.RequestId)
                        ? request.RequestId ?? ""
                        : response.RequestId,
                    OccurredAt = DateTimeOffset.UtcNow,
                    RequestType = request.GetType().Name,
                    RequestJson = JsonSerializer.Serialize(request, request.GetType(), SerializerOptions),
                    ResponseJson = JsonSerializer.Serialize(response, SerializerOptions),
                    Success = response.Success,
                    StatusCode = statusCode,
                    Error = response.Error,
                    Version = version
                },
                null));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not queue the API event for logging.");
        }
    }

    /// <summary>
    /// Queues a command after the bus has executed it.
    /// </summary>
    /// <param name="executed"></param>
    public void EnqueueCommand(CommandExecutedEventArgs executed)
    {
        try
        {
            Enqueue(new EventLogEntry(
                null,
                new CommandEvent
                {
                    OccurredAt = DateTimeOffset.UtcNow,
                    CommandType = executed.Command.GetType().Name,
                    ArgsJson = JsonSerializer.Serialize(
                        executed.Args, executed.Args.GetType(), SerializerOptions),
                    Version = executed.Version,
                    VersionChanged = executed.VersionChanged
                }));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not queue the command event for logging.");
        }
    }

    private void Enqueue(EventLogEntry entry)
    {
        if (!queue.TryWrite(entry))
        {
            logger.LogWarning("The event log queue is closed; dropping a log entry.");
        }
    }
}
