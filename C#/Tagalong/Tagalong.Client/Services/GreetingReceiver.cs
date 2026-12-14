using Tagalong.Contracts;

namespace Tagalong.Client.Services;

public sealed class GreetingReceiver(Func<string, string, Task> onGreeting) : IHubCallbacks
{
    public Task ReceiveGreeting(string name, string message) => onGreeting(name, message);

    public Task DataChanged(long tripId, LiveScope scope) => Task.CompletedTask;

    public Task UserDataChanged(UserScope scope) => Task.CompletedTask;

    public Task RemovedFromTrip(long tripId) => Task.CompletedTask;

    public Task SessionEnded() => Task.CompletedTask;
}
