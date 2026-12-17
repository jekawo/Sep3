using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

/// <summary>A trip's shared expenses.</summary>
[Route("api/trips/{tripId:long}/expenses")]
[Authorize]
[ApiController]
public class ExpensesController(
    IExpenseService expenseService,
    ITripNotifier notifier,
    INotificationService notifications) : ControllerBase
{
    /// <summary>Adds an expense, updates open pages and notifies those it was split with.</summary>
    [HttpPost]
    public async Task<IActionResult> AddExpense(long tripId, [FromBody] CreateExpenseRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await expenseService.Add(User.GetUserId(), tripId, request);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await Notify(tripId);

        // The people the expense was split with hear about it, except the one who added it.
        var userId = User.GetUserId();
        await notifications.Notify(
            result.Value!.Shares.Select(share => share.Participant.Id).Where(id => id != userId),
            NotificationType.ExpenseAdded,
            "New expense on the trip",
            $"{result.Value.Title}: {result.Value.Amount:0.00} kr",
            tripId);

        // 201 Created. There is no endpoint for a single expense yet, so the location is the trip's list.
        return Created($"/api/trips/{tripId}/expenses", result.Value);
    }

    /// <summary>Lists a trip's expenses.</summary>
    [HttpGet]
    public async Task<IActionResult> GetExpensesForTrip(long tripId)
    {
        return Ok(await expenseService.GetForTrip(User.GetUserId(), tripId));
    }
    
    /// <summary>Returns one expense, or 404 if it belongs to another trip.</summary>
    [HttpGet("{expenseId:long}")]
    public async Task<IActionResult> GetExpense(long tripId, long expenseId)
    {
        var expense = await expenseService.GetById(User.GetUserId(), expenseId);

        if (expense.TripId != tripId)
        {
            return NotFound();
        }
        return Ok(expense);
    }
    
    /// <summary>Updates an expense of the trip in the route.</summary>
    [HttpPut("{expenseId:long}")]
    public async Task<IActionResult> UpdateExpense(
        long tripId, long expenseId, [FromBody] UpdateExpenseRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }
        var userId = User.GetUserId();
        var existingExpense = await expenseService.GetById(userId, expenseId);
        if (existingExpense.TripId != tripId)
        {
            return NotFound();
        }
        var result = await expenseService.Update(userId, expenseId, request);
        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await Notify(tripId);
        return Ok(result.Value);
    }
    
    /// <summary>Deletes an expense of the trip in the route.</summary>
    [HttpDelete("{expenseId:long}")]
    public async Task<IActionResult> DeleteExpense(long tripId, long expenseId)
    {
        var userId = User.GetUserId();
        var expense = await expenseService.GetById(userId, expenseId);
        if (expense.TripId != tripId)
        {
            return NotFound();
        }
        var result = await expenseService.Delete(userId, expenseId);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await Notify(tripId);
        return NoContent();
    }

    // Expenses also change everyone's budget summary.
    private async Task Notify(long tripId)
    {
        await notifier.Changed(tripId, LiveScope.Expenses);
        await notifier.Changed(tripId, LiveScope.Budget);
    }
}
