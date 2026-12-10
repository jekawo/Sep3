using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

[Route("api/trips/{tripId:long}/travel")]
[Authorize]
[ApiController]
public class TravelBookingsController(ITravelBookingService travelBookingService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddTravelBooking(long tripId, [FromBody] CreateTravelBookingRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await travelBookingService.Add(User.GetUserId(), tripId, request);

        return result.Succeeded
            ? Created($"/api/trips/{tripId}/travel/{result.Value!.Id}", result.Value)
            : this.Failure(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetTravelBookingsForTrip(long tripId)
    {
        return Ok(await travelBookingService.GetForTrip(User.GetUserId(), tripId));
    }

    [HttpGet("{bookingId:long}")]
    public async Task<IActionResult> GetTravelBooking(long tripId, long bookingId)
    {
        var result = await travelBookingService.GetById(User.GetUserId(), tripId, bookingId);

        return result.Succeeded ? Ok(result.Value) : this.Failure(result);
    }

    [HttpPut("{bookingId:long}")]
    public async Task<IActionResult> UpdateTravelBooking(
        long tripId, long bookingId, [FromBody] UpdateTravelBookingRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await travelBookingService.Update(User.GetUserId(), tripId, bookingId, request);

        return result.Succeeded ? Ok(result.Value) : this.Failure(result);
    }

    [HttpDelete("{bookingId:long}")]
    public async Task<IActionResult> DeleteTravelBooking(long tripId, long bookingId)
    {
        var result = await travelBookingService.Delete(User.GetUserId(), tripId, bookingId);

        return result.Succeeded ? NoContent() : this.Failure(result);
    }
}
