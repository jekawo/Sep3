using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;
using Tagalong.Contracts;

namespace WebApi.Controllers;

[Route("api/trips/{tripId:long}/stays")]
[Authorize]
[ApiController]
public class StayBookingsController(
    IStayBookingService stayBookingService,
    INotificationService notifications) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddStay(
        long tripId, [FromBody] CreateStayBookingRequest request)
    {
        var userId = User.GetUserId();
        var result = await stayBookingService.Add(
            userId, tripId, request);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await notifications.Notify(
            result.Value!.Guests
                .Select(guest => guest.Id)
                .Where(id => id != userId),
            NotificationType.StayBookingAdded,
            "New stay booking on the trip",
            result.Value.Name,
            tripId);

        return Created(
            $"/api/trips/{tripId}/stays/{result.Value.Id}",
            result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> GetStaysForTrip(long tripId)
    {
        return Ok(await stayBookingService.GetForTrip(
            User.GetUserId(), tripId));
    }

    [HttpGet("{stayId:long}")]
    public async Task<IActionResult> GetStay(long tripId, long stayId)
    {
        var result = await stayBookingService.GetById(
            User.GetUserId(), tripId, stayId);

        return result.Succeeded
            ? Ok(result.Value)
            : this.Failure(result);
    }

    [HttpPut("{stayId:long}")]
    public async Task<IActionResult> UpdateStay(
        long tripId, long stayId, [FromBody] UpdateStayBookingRequest request)
    {
        var userId = User.GetUserId();
        var result = await stayBookingService.Update(
            userId, tripId, stayId, request);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }
        await notifications.Notify(
            result.Value!.Guests
                .Select(guest => guest.Id)
                .Where(id => id != userId),
            NotificationType.StayBookingUpdated,
            "Stay booking updated on the trip",
            result.Value.Name,
            tripId);

        return Ok(result.Value);
    }

    [HttpDelete("{stayId:long}")]
    public async Task<IActionResult> DeleteStay(long tripId, long stayId)
    {
        var result = await stayBookingService.Delete(
            User.GetUserId(), tripId, stayId);

        return result.Succeeded
            ? NoContent()
            : this.Failure(result);
    }
}