using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tagalong.Contracts.Request;
using WebApi.Extensions;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

// Sending invites and joining by link. A user's own direct invites (pending, accept and decline)
// are found in UsersController.
[Route("api/[controller]")]
[Authorize]
[ApiController]
public class InvitesController(IInviteService inviteService) : ControllerBase
{
    [HttpPost("links")]
    public async Task<IActionResult> CreateInviteLink([FromBody] CreateInviteLinkRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var link = await inviteService.CreateLink(User.GetUserId(), request);

        return StatusCode(StatusCodes.Status201Created, link);
    }

    // The token is sent in the body, because URLs are more likely to end up in logs.
    [HttpPost("links/accept")]
    public async Task<IActionResult> AcceptInviteLink([FromBody] AcceptInviteLinkRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        return Ok(await inviteService.AcceptLink(User.GetUserId(), request.Token));
    }

    [HttpPost("direct")]
    public async Task<IActionResult> CreateDirectInvites([FromBody] CreateDirectInviteRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var invites = await inviteService.CreateDirect(User.GetUserId(), request);

        return StatusCode(StatusCodes.Status201Created, invites);
    }
}
