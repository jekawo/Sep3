using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
[ApiController]
public class TripsController(
    ITripService tripService,
    ITripNotifier notifier,
    INotificationService notifications) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateTrip([FromBody] CreateTripRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var trip = await tripService.Create(User.GetUserId(), request);

        return StatusCode(StatusCodes.Status201Created, trip);
    }

    [HttpPut("{tripId:long}")]
    public async Task<IActionResult> UpdateTrip(long tripId, [FromBody] UpdateTripRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var trip = await tripService.Update(User.GetUserId(), tripId, request);

        // Open trip pages fetch again, and so do the members' trip lists.
        await notifier.Changed(tripId, LiveScope.Trip);
        foreach (var member in trip.Participants)
        {
            await notifier.UserChanged(member.Id, UserScope.Trips);
        }

        return Ok(trip);
    }

    [HttpDelete("{tripId:long}")]
    public async Task<IActionResult> DeleteTrip(long tripId)
    {
        var userId = User.GetUserId();
        var trip = await tripService.Delete(userId, tripId);

        foreach (var member in trip.Participants)
        {
            // Drops the trip from their open pages, then refreshes their trip list.
            await notifier.Boot(tripId, member.Id);
            await notifier.UserChanged(member.Id, UserScope.Trips);
        }

        // The other members hear about it. No trip id: the notification would be removed with it.
        var organizer = trip.Participants.FirstOrDefault(member => member.Id == userId)?.Name;
        await notifications.Notify(
            trip.Participants.Select(member => member.Id).Where(id => id != userId),
            NotificationType.TripDeleted,
            "Trip deleted",
            $"{organizer ?? "The organizer"} deleted {trip.Title}",
            actorId: userId);

        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> GetTripsForUser([FromQuery] bool inactive)
    {
        return Ok(await tripService.GetTripsForUser(User.GetUserId(), inactive));
    }
}
