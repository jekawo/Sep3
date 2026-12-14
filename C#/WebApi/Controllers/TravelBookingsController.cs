using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;
using Tagalong.Contracts;

namespace WebApi.Controllers;

[Route("api/trips/{tripId:long}/travel")]
[Authorize]
[ApiController]
public class TravelBookingsController(
    ITravelBookingService travelBookingService,
    INotificationService notifications) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddTravelBooking(long tripId,
        [FromBody] CreateTravelBookingRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var userId = User.GetUserId();
        var result = await travelBookingService.Add(userId, tripId, request);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await notifications.Notify(
            result.Value!.Travellers
                .Select(traveller => (long)traveller.Id)
                .Where(id => id != userId),
            NotificationType.TravelBookingAdded,
            "New travel booking on the trip",
            result.Value.From,
            tripId);

        return Created(
            $"/api/trips/{tripId}/travel/{result.Value.Id}",
            result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> GetTravelBookingsForTrip(long tripId)
    {
        return Ok(
            await travelBookingService.GetForTrip(User.GetUserId(), tripId));
    }

    [HttpGet("{bookingId:long}")]
    public async Task<IActionResult> GetTravelBooking(long tripId,
        long bookingId)
    {
        var result =
            await travelBookingService.GetById(User.GetUserId(), tripId,
                bookingId);

        return result.Succeeded ? Ok(result.Value) : this.Failure(result);
    }

    [HttpPut("{bookingId:long}")]
    public async Task<IActionResult> UpdateTravelBooking(
        long tripId, long bookingId,
        [FromBody] UpdateTravelBookingRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var userId = User.GetUserId();
        var result = await travelBookingService.Update(userId, tripId,
            bookingId, request);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await notifications.Notify(
            result.Value!.Travellers
                .Select(traveller => (long)traveller.Id)
                .Where(id => id != userId),
            NotificationType.TravelBookingUpdated,
            "Travel booking updated on the trip",
            result.Value.From,
            tripId);

        return Ok(result.Value);
    }

    [HttpDelete("{bookingId:long}")]
    public async Task<IActionResult> DeleteTravelBooking(long tripId,
        long bookingId)
    {
        var result =
            await travelBookingService.Delete(User.GetUserId(), tripId,
                bookingId);

        return result.Succeeded ? NoContent() : this.Failure(result);
    }
}