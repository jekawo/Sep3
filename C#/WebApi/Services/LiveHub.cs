using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Tagalong.Contracts;

namespace WebApi.Services;

// Only callers with a valid token can connect. Inside the hub, Context.User describes the caller.
[Authorize]
public class LiveHub : Hub<IHubCallbacks>, ILiveHub
{
    public async Task<string> SayHello(string name)
    {
        var message = $"Hello {name}";

        await Clients.Others.ReceiveGreeting(name, message);

        return message;
    }
}
