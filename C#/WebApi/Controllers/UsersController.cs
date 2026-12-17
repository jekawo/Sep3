using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tagalong.Contracts;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;
using WebApi.Extensions;
using WebApi.Services;
using WebApi.Services.Interfaces;

namespace WebApi.Controllers;

// "[controller]" is replaced by the class name without "Controller", giving api/users.
// [ApiController] answers 400 by itself when the body cannot be read into the request type.
// Rules checked by our Validate methods answer 422 instead.
[Route("api/[controller]")]
[ApiController]
// The parameters on the class line are a primary constructor: they are injected by
// dependency injection and can be used in every method.
public class UsersController(
    IUserService userService,
    IAuthenticationService authenticationService,
    IInviteService inviteService,
    ITripNotifier notifier,
    IAccountKeyService accountKeys) : ControllerBase
{
    /// <summary>Registers a user. The response holds the recovery code, which is shown only once.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await userService.Create(request);

        return result.Succeeded
            ? StatusCode(StatusCodes.Status201Created, new RecoveryCodeResponse(result.Value!))
            : this.Failure(result);
    }

    /// <summary>Returns the logged-in user.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMe()
    {
        var user = await userService.Get(User.GetUserId());

        return user is null ? NotFound() : Ok(user.ToResponse());
    }

    /// <summary>Updates the caller's own account. Requires the password.</summary>
    [HttpPut]
    [Authorize]
    public async Task<IActionResult> UpdateUser([FromBody] UpdateUserRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        // "User" is not our User model. It is the property on ControllerBase describing the caller.
        var result = await userService.Update(User.GetUserId(), request);

        return result.Succeeded ? NoContent() : this.Failure(result);
    }

    /// <summary>Deletes the caller's account and ends their live connections.</summary>
    [HttpDelete]
    [Authorize]
    public async Task<IActionResult> DeleteUser([FromBody] DeleteUserRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var userId = User.GetUserId();
        var result = await userService.Delete(userId, request.Password);

        if (!result.Succeeded)
        {
            return this.Failure(result);
        }

        await notifier.Disconnect(userId);

        // The other members now see "Deleted user" instead of the name.
        foreach (var tripId in result.Value!)
        {
            await notifier.Changed(tripId, LiveScope.Trip);
        }

        return NoContent();
    }

    /// <summary>Checks the credentials and returns an access token and a refresh token.</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var user = await userService.LoginByUsernameOrEmail(request.UsernameOrEmail, request.Password);

        // The same answer for an unknown user and a wrong password,
        // so login does not reveal which of the two was wrong.
        if (user is null)
        {
            return Unauthorized();
        }

        // The password is only here now, so this is where the private key is opened.
        var unlocked = await accountKeys.Unlock(user.Id, request.Password);
        var login = await authenticationService.CreateLogin(user, unlocked.PrivateKey);
        login.RecoveryCode = unlocked.RecoveryCode;

        return Ok(login);
    }

    // No [Authorize]: the caller has forgotten the password. The recovery code proves who they are.
    [HttpPost("recover")]
    [EnableRateLimiting(Constants.RecoveryRateLimit)]
    public async Task<IActionResult> Recover([FromBody] RecoverAccountRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        // One answer for an unknown user and a wrong code.
        var recoveryCode = await userService.Recover(request);

        return recoveryCode is null ? Unauthorized() : Ok(new RecoveryCodeResponse(recoveryCode));
    }

    /// <summary>Replaces the caller's recovery code. Requires the password.</summary>
    [HttpPost("recovery-code")]
    [Authorize]
    public async Task<IActionResult> NewRecoveryCode([FromBody] NewRecoveryCodeRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var result = await userService.NewRecoveryCode(User.GetUserId(), request.Password);

        return result.Succeeded ? Ok(new RecoveryCodeResponse(result.Value!)) : this.Failure(result);
    }

    /// <summary>Lists the direct invites waiting for the caller.</summary>
    [HttpGet("invites/pending")]
    [Authorize]
    public async Task<IActionResult> GetPendingInvites()
    {
        return Ok(await inviteService.GetPending(User.GetUserId()));
    }

    /// <summary>Accepts a direct invite, which makes the caller a member of the trip.</summary>
    [HttpPost("invites/{inviteId:long}/accept")]
    [Authorize]
    public async Task<IActionResult> AcceptInvite(long inviteId)
    {
        var userId = User.GetUserId();
        var trip = await inviteService.AcceptDirect(userId, inviteId);

        await notifier.Changed(trip.Id, LiveScope.Trip);
        await notifier.UserChanged(userId, UserScope.Trips);
        await notifier.UserChanged(userId, UserScope.Invites);

        return Ok(trip);
    }

    /// <summary>Declines a direct invite.</summary>
    [HttpPost("invites/{inviteId:long}/decline")]
    [Authorize]
    public async Task<IActionResult> DeclineInvite(long inviteId)
    {
        var userId = User.GetUserId();
        await inviteService.DeclineDirect(userId, inviteId);

        await notifier.UserChanged(userId, UserScope.Invites);

        return NoContent();
    }

    // No [Authorize] on refresh and logout: the access token has often expired when they are
    // called, and holding the refresh token is what proves who the caller is.
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        var login = await authenticationService.Refresh(request.RefreshToken);

        return login is null ? Unauthorized() : Ok(login);
    }

    /// <summary>Ends the session of the refresh token and the user's live connections.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        if (!request.Validate(ModelState))
        {
            return UnprocessableEntity(ModelState);
        }

        // Succeeds even for unknown tokens: either way the caller is logged out.
        var userId = await authenticationService.Logout(request.RefreshToken);

        // Logging out ends the live connections of every device, instead of trusting them to close themselves.
        if (userId is long id)
        {
            await notifier.Disconnect(id);
        }

        return NoContent();
    }
}
