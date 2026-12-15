using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

public class HttpNotificationService(HttpClient client, TokenStore tokenStore) : INotificationService
{
    public async Task<List<NotificationDto>> GetNotificationsAsync(bool unreadOnly = false)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, $"/api/notifications?unreadOnly={unreadOnly.ToString().ToLowerInvariant()}");

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<NotificationDto>>() ?? [];
    }

    public async Task<long> GetUnreadCountAsync()
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, "/api/notifications/unread-count");

        response.EnsureSuccessStatusCode();

        var count = await response.Content.ReadFromJsonAsync<UnreadCountResponse>();

        return count?.Count ?? 0;
    }

    public async Task MarkReadAsync(long notificationId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/notifications/{notificationId}/read");

        response.EnsureSuccessStatusCode();
    }

    public async Task MarkAllReadAsync()
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, "/api/notifications/read-all");

        response.EnsureSuccessStatusCode();
    }
}
