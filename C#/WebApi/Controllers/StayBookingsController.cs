using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

[Route("api/trips/{tripId:long}/stays")]
[Authorize]
[ApiController]
public class StayBookingsController(
    IStayBookingService stayBookingService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddStay(
        long tripId, [FromBody] CreateStayBookingRequest request)
    {
        var result = await stayBookingService.Add(
            User.GetUserId(), tripId, request);

        return result.Succeeded
            ? Created($"/api/trips/{tripId}/stays/{result.Value!.Id}", result.Value)
            : this.Failure(result);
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
        var result = await stayBookingService.Update(
            User.GetUserId(), tripId, stayId, request);

        return result.Succeeded
            ? Ok(result.Value)
            : this.Failure(result);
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