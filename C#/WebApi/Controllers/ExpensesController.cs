using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

[Route("api/trips/{tripId:long}/expenses")]
[Authorize]
[ApiController]
public class ExpensesController(IExpenseService expenseService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddExpense(long tripId, [FromBody] CreateExpenseRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await expenseService.Add(User.GetUserId(), tripId, request);

        // 201 Created. There is no endpoint for a single expense yet, so the location is the trip's list.
        return result.Succeeded
            ? Created($"/api/trips/{tripId}/expenses", result.Value)
            : this.Failure(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetExpensesForTrip(long tripId)
    {
        return Ok(await expenseService.GetForTrip(User.GetUserId(), tripId));
    }
    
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
        return result.Succeeded
            ? Ok(result.Value)
            : this.Failure(result);
    }
    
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

        return result.Succeeded
            ? NoContent()
            : this.Failure(result);
    }
}
