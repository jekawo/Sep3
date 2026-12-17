using Tagalong.Contracts;

namespace Tagalong.Client.Services;

/// <summary>Hub callbacks for the demo on the home page: only greetings are handled.</summary>
public sealed class GreetingReceiver(Func<string, string, Task> onGreeting) : IHubCallbacks
{
    /// <inheritdoc />
    public Task ReceiveGreeting(string name, string message) => onGreeting(name, message);

    /// <inheritdoc />
    public Task DataChanged(long tripId, LiveScope scope) => Task.CompletedTask;

    /// <inheritdoc />
    public Task UserDataChanged(UserScope scope) => Task.CompletedTask;

    /// <inheritdoc />
    public Task RemovedFromTrip(long tripId) => Task.CompletedTask;

    /// <inheritdoc />
    public Task SessionEnded() => Task.CompletedTask;
}
