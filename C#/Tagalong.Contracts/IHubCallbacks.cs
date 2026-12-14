using Tagalong.Contracts.DTOs;

namespace Tagalong.Contracts;

public interface IHubCallbacks
{
    Task ReceiveGreeting(string name, string message);

    Task ReceiveNotification(NotificationDto notification);
}
