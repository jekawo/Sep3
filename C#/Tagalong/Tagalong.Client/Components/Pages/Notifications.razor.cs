using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

public partial class Notifications : ComponentBase, IDisposable
{
    public Notifications(INotificationService notificationService, NotificationState state, NavigationManager nav)
    {
        NotificationService = notificationService;
        State = state;
        Nav = nav;
    }

    private readonly INotificationService NotificationService;
    private readonly NotificationState State;
    private readonly NavigationManager Nav;

    private List<NotificationDto> notifications = new();
    private bool loading = true;
    private bool busy;
    private string? error;

    private int UnreadCount => notifications.Count(n => n.ReadAt is null);

    protected override async Task OnInitializedAsync()
    {
        State.OnChange += HandleStateChanged;

        await LoadAsync();
    }

    private async Task LoadAsync(bool silent = false)
    {
        if (!silent)
        {
            loading = true;
            error = null;
        }

        try
        {
            notifications = await NotificationService.GetNotificationsAsync();
        }
        catch (Exception)
        {
            if (!silent)
                error = "We couldn't load your notifications. Try again.";
        }
        finally
        {
            loading = false;
        }
    }

    // A new notification arrived, or some were read on another device: fetch the list again.
    private void HandleStateChanged() =>
        _ = InvokeAsync(async () =>
        {
            await LoadAsync(silent: true);
            StateHasChanged();
        });

    private static bool IsPendingInvite(NotificationDto notification) =>
        notification.Type == NotificationType.InviteReceived
        && notification.InviteId is not null
        && notification.InviteStatus == InviteStatus.Pending;

    // A pending invite opens the invite, where it can be accepted or declined. Anything else
    // opens its trip, if it still has one.
    private static string Href(NotificationDto notification)
    {
        if (IsPendingInvite(notification))
            return $"invites/{notification.InviteId}";

        return notification.TripId is long tripId ? $"trips/{tripId}/activities" : "notifications";
    }

    private static string Meta(NotificationDto notification)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(notification.TripTitle))
            parts.Add(notification.TripTitle);

        parts.Add(notification.CreatedAt.ToLocalTime().ToString("d MMM, HH:mm"));

        return string.Join(" · ", parts);
    }

    // Marks the notification as read and goes to where it points.
    private async Task OpenAsync(NotificationDto notification)
    {
        if (notification.ReadAt is null)
        {
            try
            {
                await NotificationService.MarkReadAsync(notification.Id);
                await State.RefreshAsync();
            }
            catch (Exception)
            {
                // Opening it is more important than the read mark.
            }
        }

        Nav.NavigateTo(Href(notification));
    }

    private async Task MarkAllReadAsync()
    {
        busy = true;
        error = null;

        try
        {
            await NotificationService.MarkAllReadAsync();
            await LoadAsync(silent: true);
            await State.RefreshAsync();
        }
        catch (Exception)
        {
            error = "We couldn't mark your notifications as read. Try again.";
        }
        finally
        {
            busy = false;
        }
    }

    public void Dispose() => State.OnChange -= HandleStateChanged;
}
