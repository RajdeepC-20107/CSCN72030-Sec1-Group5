using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SCADAHMI_API.Data;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// Read-only endpoints for browsing logged API requests and command executions.
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class LogsController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// Returns recent API request/response log entries, newest first.
    /// </summary>
    [HttpGet("api")]
    public async Task<IActionResult> GetApiEvents(
        [FromQuery] int take = 100,
        [FromQuery] int skip = 0,
        [FromQuery] string? requestType = null,
        [FromQuery] bool? success = null,
        [FromQuery] string? requestId = null,
        [FromQuery] int? statusCode = null)
    {
        take = ClampTake(take);
        skip = Math.Max(0, skip);

        IQueryable<ApiEvent> query = db.ApiEvents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(requestType))
        {
            string needle = requestType.Trim();
            query = query.Where(e => e.RequestType.Contains(needle));
        }

        if (success.HasValue)
        {
            query = query.Where(e => e.Success == success.Value);
        }

        if (!string.IsNullOrWhiteSpace(requestId))
        {
            string needle = requestId.Trim();
            query = query.Where(e => e.RequestId.Contains(needle));
        }

        if (statusCode.HasValue)
        {
            query = query.Where(e => e.StatusCode == statusCode.Value);
        }

        int total = await query.CountAsync();
        List<ApiEvent> items = await query
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        return Ok(new { total, skip, take, items });
    }

    /// <summary>
    /// Returns recent command log entries, newest first.
    /// </summary>
    [HttpGet("commands")]
    public async Task<IActionResult> GetCommandEvents(
        [FromQuery] int take = 100,
        [FromQuery] int skip = 0,
        [FromQuery] string? commandType = null,
        [FromQuery] bool? versionChanged = null)
    {
        take = ClampTake(take);
        skip = Math.Max(0, skip);

        IQueryable<CommandEvent> query = db.CommandEvents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(commandType))
        {
            string needle = commandType.Trim();
            query = query.Where(e => e.CommandType.Contains(needle));
        }

        if (versionChanged.HasValue)
        {
            query = query.Where(e => e.VersionChanged == versionChanged.Value);
        }

        int total = await query.CountAsync();
        List<CommandEvent> items = await query
            .OrderByDescending(e => e.OccurredAt)
            .ThenByDescending(e => e.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        return Ok(new { total, skip, take, items });
    }

    private static int ClampTake(int take) => Math.Clamp(take, 1, 200);
}
