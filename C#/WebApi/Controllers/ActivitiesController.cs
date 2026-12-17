using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using WebApi.Services;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

// The routes start in two places (a trip's activities and a single activity),
// so each action gives the rest of its route.
[Route("api")]
[Authorize]
[ApiController]
public class ActivitiesController(
    IActivityService activityService,
    ITripNotifier notifier,
    INotificationService notifications,
    ITripService trips) : ControllerBase
{
    /// <summary>Adds an activity to a trip, then tells the other members live and by notification.</summary>
    [HttpPost("trips/{tripId:long}/activities")]
    public async Task<IActionResult> AddActivity(long tripId,
        [FromBody] CreateActivityRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }


        var userId = User.GetUserId();
        var members = await trips.GetMembers(userId, tripId);
        var activity = await activityService.Add(userId, tripId, request);

        await notifier.Changed(tripId, LiveScope.Activities);
        await notifications.Notify(
            members.Select(member => member.Id).Where(id => id != userId),
            NotificationType.ActivityAdded,
            "New activity on the trip",
            activity.Title,
            tripId);


        // 201 Created, with a Location header pointing at GetActivityById for the new activity.
        return CreatedAtAction(nameof(GetActivityById),
            new { id = activity.Id }, activity);
    }

    /// <summary>Lists a trip's activities.</summary>
    [HttpGet("trips/{tripId:long}/activities")]
    public async Task<IActionResult> GetActivitiesForTrip(long tripId)
    {
        return Ok(await activityService.GetForTrip(User.GetUserId(), tripId));
    }

    /// <summary>Returns one activity.</summary>
    [HttpGet("activities/{id:long}")]
    public async Task<IActionResult> GetActivityById(long id)
    {
        return Ok(await activityService.GetById(User.GetUserId(), id));
    }

    /// <summary>Updates an activity and tells open trip pages.</summary>
    [HttpPut("activities/{id:long}")]
    public async Task<IActionResult> UpdateActivity(long id,
        [FromBody] UpdateActivityRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var userId = User.GetUserId();
        var result =
            await activityService.Update(userId, id, request);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        var activity = result.Value!;
        var members = await trips.GetMembers(userId, activity.TripId);

        await notifier.Changed(activity.TripId, LiveScope.Activities);
        await notifications.Notify(
            members.Select(member => member.Id)
                .Where(memberId => memberId != userId),
            NotificationType.ActivityUpdated,
            "Activity updated on the trip",
            activity.Title,
            activity.TripId);
        return Ok(activity);
    }

    /// <summary>Deletes an activity and tells open trip pages.</summary>
    [HttpDelete("activities/{id:long}")]
    public async Task<IActionResult> DeleteActivity(long id)
    {
        var userId = User.GetUserId();

        // Read first: after the delete the activity's trip can't be looked up anymore.
        var activity = await activityService.GetById(userId, id);
        var result = await activityService.Delete(userId, id);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await notifier.Changed(activity.TripId, LiveScope.Activities);

        return NoContent();
    }

    // No body: calling the endpoint is the upvote.
    [HttpPost("activities/{id:long}/vote")]
    public async Task<IActionResult> Vote(long id)
    {
        var activity = await activityService.Upvote(User.GetUserId(), id);

        await notifier.Changed(activity.TripId, LiveScope.Activities);

        return Ok(activity);
    }

    /// <summary>Removes the caller's vote from an activity.</summary>
    [HttpDelete("activities/{id:long}/vote")]
    public async Task<IActionResult> RemoveVote(long id)
    {
        var activity = await activityService.RemoveVote(User.GetUserId(), id);

        await notifier.Changed(activity.TripId, LiveScope.Activities);

        return Ok(activity);
    }
}