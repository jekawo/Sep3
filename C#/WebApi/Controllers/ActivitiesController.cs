using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

// The routes start in two places (a trip's activities and a single activity),
// so each action gives the rest of its route.
[Route("api")]
[Authorize]
[ApiController]
public class ActivitiesController(IActivityService activityService) : ControllerBase
{
    [HttpPost("trips/{tripId:long}/activities")]
    public async Task<IActionResult> AddActivity(long tripId, [FromBody] CreateActivityRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var activity = await activityService.Add(User.GetUserId(), tripId, request);

        // 201 Created, with a Location header pointing at GetActivityById for the new activity.
        return CreatedAtAction(nameof(GetActivityById), new { id = activity.Id }, activity);
    }

    [HttpGet("trips/{tripId:long}/activities")]
    public async Task<IActionResult> GetActivitiesForTrip(long tripId)
    {
        return Ok(await activityService.GetForTrip(User.GetUserId(), tripId));
    }

    [HttpGet("activities/{id:long}")]
    public async Task<IActionResult> GetActivityById(long id)
    {
        return Ok(await activityService.GetById(User.GetUserId(), id));
    }

    [HttpPut("activities/{id:long}")]
    public async Task<IActionResult> UpdateActivity(long id, [FromBody] UpdateActivityRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await activityService.Update(User.GetUserId(), id, request);

        return result.Succeeded ? Ok(result.Value) : this.Failure(result);
    }

    // No body: calling the endpoint is the upvote.
    [HttpPost("activities/{id:long}/vote")]
    public async Task<IActionResult> Vote(long id)
    {
        return Ok(await activityService.Upvote(User.GetUserId(), id));
    }

    [HttpDelete("activities/{id:long}/vote")]
    public async Task<IActionResult> RemoveVote(long id)
    {
        return Ok(await activityService.RemoveVote(User.GetUserId(), id));
    }
}
