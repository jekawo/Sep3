using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Tagalong.Contracts;
using WebApi.Services;

namespace WebApi.Controllers;

/// <summary>
/// Demo endpoint that sends a greeting over SignalR to every client. Not part of the activity feature.
/// </summary>
[Obsolete("This controller is leftover from POC.")]
[ApiController]
[Route("/Activity")]
public class Activity(IHubContext<LiveHub, IHubCallbacks> hub) : ControllerBase
{
    /// <summary>Broadcasts a greeting built from the posted text.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateActivity([FromBody] string activity)
    {
        if (string.IsNullOrWhiteSpace(activity))
        {
            return BadRequest();
        }

        var name = activity + " - Activity";
        var message = $"Hello {name}";

        // A hub can't be injected (SignalR creates it per call); IHubContext pushes to connected clients.
        await hub.Clients.All.ReceiveGreeting(name, message);

        return Ok(message);
    }
}
