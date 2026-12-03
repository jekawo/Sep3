using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
[ApiController]
public class EmergencyContactsController (
    IEmergencyContactService emergencyContactService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddEmergencyContact([FromBody] AddEmergencyContactRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var contact = await emergencyContactService.Add(
            User.GetUserId(), request);
        return StatusCode(StatusCodes.Status201Created, contact);
    }
}