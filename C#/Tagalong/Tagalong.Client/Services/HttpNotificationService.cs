using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpNotificationService : INotificationService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpNotificationService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    public async Task<List<NotificationDto>> GetNotificationsAsync(bool unreadOnly = false)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, $"/api/notifications?unreadOnly={unreadOnly.ToString().ToLowerInvariant()}");

        response.EnsureSuccessStatusCode();

        List<NotificationDto>? notifications =
            await response.Content.ReadFromJsonAsync<List<NotificationDto>>();

        return notifications ?? new List<NotificationDto>();
    }

    public async Task<long> GetUnreadCountAsync()
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, "/api/notifications/unread-count");

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<long>();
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