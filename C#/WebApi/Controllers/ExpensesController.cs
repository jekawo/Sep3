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
}
