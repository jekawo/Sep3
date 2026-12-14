using Microsoft.AspNetCore.SignalR;
using WebApi.Extensions;

namespace WebApi.Infrastructure;
public class UserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User.Identity?.IsAuthenticated == true
            ? connection.User.GetUserId().ToString()
            : null;
}