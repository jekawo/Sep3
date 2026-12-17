using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

/// <summary>The caller's emergency contacts and those of the members of a trip.</summary>
[Route("api/[controller]")]
[Authorize]
[ApiController]
public class EmergencyContactsController(
    IEmergencyContactService emergencyContactService) : ControllerBase
{
    /// <summary>Adds an emergency contact for the caller.</summary>
    [HttpPost]
    public async Task<IActionResult> AddEmergencyContact(
        [FromBody] AddEmergencyContactRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var contact = await emergencyContactService.Add(
            User.GetUserId(), request);

        return StatusCode(StatusCodes.Status201Created, contact);
    }

    /// <summary>Updates the caller's contact with the given phone number.</summary>
    [HttpPut("{phone}")]
    public async Task<IActionResult> UpdateEmergencyContact(
        string phone, [FromBody] UpdateEmergencyContactRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var contact = await emergencyContactService.Update(
            User.GetUserId(), phone, request);

        return Ok(contact);
    }

    /// <summary>Deletes the caller's contact with the given phone number.</summary>
    [HttpDelete("{phone}")]
    public async Task<IActionResult> DeleteEmergencyContact(string phone)
    {
        await emergencyContactService.Delete(User.GetUserId(), phone);

        return NoContent();
    }

    /// <summary>Lists the caller's own contacts.</summary>
    [HttpGet]
    public async Task<IActionResult> GetMyEmergencyContacts()
    {
        var contacts = await emergencyContactService.GetMine(User.GetUserId());

        return Ok(contacts);
    }

    /// <summary>Lists the emergency contacts of everyone on a trip.</summary>
    [HttpGet("trips/{tripId:long}")]
    public async Task<IActionResult> GetTripEmergencyContacts(
        long tripId)
    {
        if (tripId <= 0)
        {
            return UnprocessableEntity("Invalid trip ID.");
        }

        var response = await emergencyContactService.GetByTrip(
            tripId, User.GetUserId());

        return Ok(response);
    }
}