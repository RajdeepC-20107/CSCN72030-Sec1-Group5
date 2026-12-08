using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Services;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_API.Contracts.Responses;
using SCADAHMI_Project;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// Starts and ends the show. The automatic lights follow it: they dim when
/// it starts and rise when someone moves while it plays. Starting also tells
/// the player to play and ending tells it to pause, with explicit commands,
/// so calling either twice is harmless.
/// <para>
/// The show changes state even when the player cannot be controlled (nothing
/// is playing, or this is not a Mac). In that case the response still succeeds
/// and its "error" field carries the playback problem as a warning.
/// </para>
/// </summary>
/// <param name="deviceRegistry"></param>
/// <param name="lighting"></param>
/// <param name="playbackState"></param>
[Route("api/[controller]")]
[ApiController]
public class ShowController(
    DeviceRegistry deviceRegistry,
    LightingAutomation lighting,
    PlaybackStateService playbackState) : ControllerBase
{
    /// <summary>
    /// Whether the show is playing.
    /// </summary>
    [HttpGet]
    public IActionResult Get() =>
        Ok(new ShowStateDto(lighting.ShowPlaying));

    /// <summary>
    /// Starts the show, tells the player to play, and dims the lights.
    /// </summary>
    [HttpPost("start")]
    public IActionResult Start()
    {
        string? playbackProblem = ControlPlayback(AudioPlaybackAction.Play);
        lighting.StartShow();
        return Respond(playbackProblem);
    }

    /// <summary>
    /// Ends the show and tells the player to pause.
    /// </summary>
    [HttpPost("end")]
    public IActionResult End()
    {
        string? playbackProblem = ControlPlayback(AudioPlaybackAction.Pause);
        lighting.EndShow();
        return Respond(playbackProblem);
    }

    [HttpPost("prev")]
    public IActionResult Previous()
    {
        string? playbackProblem = ControlPlayback(AudioPlaybackAction.PreviousTrack);
        return Respond(playbackProblem);
    }

    [HttpPost("next")]
    public IActionResult Next()
    {
        string? playbackProblem = ControlPlayback(AudioPlaybackAction.NextTrack);
        return Respond(playbackProblem);
    }

    /// <summary>
    /// Runs a playback action on every playback device.
    /// </summary>
    /// <returns>A description of what went wrong, or null when playback did what was asked.</returns>
    private string? ControlPlayback(AudioPlaybackAction action)
    {
        List<Guid> targets = deviceRegistry.GetDevicesOfType<AudioPlayback>()
            .Select(d => d.Guid)
            .ToList();

        if (targets.Count == 0)
        {
            return "No playback device is registered.";
        }

        PlaybackOutcome outcome = new();

        CommandBus.Publish(
            new AudioPlaybackCommand(),
            new AudioPlaybackCommandArgs(targets, action, null, outcome),
            deviceRegistry
        );

        PlaybackResult? failure = outcome.FirstFailure;

        return failure is null
            ? null
            : $"Playback ({action}): {failure.Status}: {failure.Message}";
    }

    private IActionResult Respond(string? playbackProblem)
    {
        // Tell SignalR clients right away instead of at the next one-second check.
        _ = Task.Run(() => playbackState.PublishIfChangedAsync());

        return Ok(new ApiResponse(
            Guid.NewGuid().ToString(),
            true,
            new ShowStateDto(lighting.ShowPlaying),
            playbackProblem));
    }
}
