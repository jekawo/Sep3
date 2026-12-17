using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

/// <summary>A trip's budget summary and the caller's personal budget.</summary>
[Route("api")]
[Authorize]
[ApiController]
public class BudgetController(IBudgetService budgetService, ITripService tripService) : ControllerBase
{
    /// <summary>Returns the caller's budget summary for a trip.</summary>
    [HttpGet("trips/{tripId:long}/budget")]
    public async Task<IActionResult> GetBudgetSummary([FromRoute]long tripId)
    {
        var userId = User.GetUserId();
        var budgetSummary = await budgetService.GetBudgetSummaryAsync(tripId, userId);
        return Ok(budgetSummary);
    }

    // The budget is the caller's own, so the caller comes from the token and no user id is in the route.
    // PUT replaces it, and sending no budget removes it.
    [HttpPut("trips/{tripId:long}/budget")]
    public async Task<IActionResult> SetBudget([FromRoute] long tripId, [FromBody] SetBudgetRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        await tripService.SetBudget(User.GetUserId(), tripId, request);

        return NoContent();
    }
}
