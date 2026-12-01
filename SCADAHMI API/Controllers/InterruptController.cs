using Microsoft.AspNetCore.Mvc;
using SCADAHMI_API.Contracts.DTOs;
using SCADAHMI_Project;

namespace SCADAHMI_API.Controllers;

/// <summary>
/// Request body for changing the interrupt settings. A missing field is left as it is.
/// </summary>
public sealed record InterruptSettingsRequest(
    bool? NoInterrupt,
    bool? CallRuleEnabled,
    int? FaultThreshold
);

/// <summary>
/// Request body carrying one phone number.
/// </summary>
public sealed record PhoneNumberRequest(string Number);

/// <summary>
/// The API controller for interrupt mode: the settings, the important
/// numbers, simulated incoming calls, and the current interrupt state.
/// </summary>
/// <param name="handler"></param>
/// <param name="registry"></param>
[Route("api/[controller]")]
[ApiController]
public class InterruptController(
    InterruptHandler handler,
    DeviceRegistry registry
) : ControllerBase
{
    /// <summary>
    /// The current interrupt state and settings.
    /// </summary>
    [HttpGet]
    public IActionResult Get() => Ok(InterruptStateDto.Create(handler, registry));

    /// <summary>
    /// Changes No Interrupt, the Incoming call rule and the fault threshold.
    /// </summary>
    /// <returns>HTTP 400 when the threshold is outside 1 to 10.</returns>
    [HttpPut("settings")]
    public IActionResult UpdateSettings(InterruptSettingsRequest request)
    {
        if(request.FaultThreshold is int threshold && !handler.SetFaultThreshold(threshold))
        {
            return BadRequest(new
            {
                Error = $"The fault threshold must be {InterruptHandler.MinFaultThreshold} "
                    + $"to {InterruptHandler.MaxFaultThreshold}."
            });
        }

        if(request.NoInterrupt is bool noInterrupt)
        {
            handler.SetNoInterrupt(noInterrupt);
        }

        if(request.CallRuleEnabled is bool callRule)
        {
            handler.SetCallRule(callRule);
        }

        return Ok(InterruptStateDto.Create(handler, registry));
    }

    /// <summary>
    /// Adds an important number.
    /// </summary>
    /// <returns>HTTP 400 for an invalid number, HTTP 409 for a duplicate.</returns>
    [HttpPost("numbers")]
    public IActionResult AddNumber(PhoneNumberRequest request) =>
        handler.AddNumber(request.Number) switch
        {
            AddNumberResult.Added => Ok(InterruptStateDto.Create(handler, registry)),
            AddNumberResult.Duplicate => Conflict(new { Error = "That number is already on the list." }),
            _ => BadRequest(new
            {
                Error = $"A number needs {InterruptHandler.MinDigits} to {InterruptHandler.MaxDigits} digits."
            })
        };

    /// <summary>
    /// Removes an important number.
    /// </summary>
    /// <returns>HTTP 404 when the number is not on the list.</returns>
    [HttpDelete("numbers/{number}")]
    public IActionResult RemoveNumber(string number) =>
        handler.RemoveNumber(number)
            ? Ok(InterruptStateDto.Create(handler, registry))
            : NotFound(new { Error = "That number is not on the list." });

    /// <summary>
    /// Simulates an incoming call. The response says whether it interrupts.
    /// </summary>
    [HttpPost("calls")]
    public IActionResult ReceiveCall(PhoneNumberRequest request)
    {
        bool interrupts = handler.ReceiveCall(request.Number);
        return Ok(new { Interrupts = interrupts, State = InterruptStateDto.Create(handler, registry) });
    }

    /// <summary>
    /// Ends the active call.
    /// </summary>
    [HttpPost("calls/end")]
    public IActionResult EndCall()
    {
        handler.EndCall();
        return Ok(InterruptStateDto.Create(handler, registry));
    }
}
