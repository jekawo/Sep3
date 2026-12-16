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
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

public partial class AddActivity : ComponentBase
{
    public AddActivity(IActivityService activityService, NavigationManager navigation)
    {
        ActivityService = activityService;
        Navigation = navigation;
    }

    private readonly IActivityService ActivityService;
    private readonly NavigationManager Navigation;

    [Parameter] public int TripId { get; set; }

    private CreateActivityRequest request = new();

    private string ActivitiesHref => $"/trips/{TripId}/activities";

    private readonly string[] categories =
    {
        "Sightseeing",
        "Food",
        "Nightlife",
        "Outdoor",
        "Culture"
    };

    private void SelectCategory(string category)
    {
        request.Category = request.Category == category
            ? null
            : category;
    }
    
    private bool creating = false;
    private string? error;

    private async Task CreateActivityAsync()
    {
        error = null;

        if (!string.IsNullOrWhiteSpace(request.Link)
            && (!Uri.TryCreate(request.Link, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrWhiteSpace(uri.Host)))
        {
            error = "Please enter a valid link starting with http:// or https://.";
            return;
        }

        request.Link = string.IsNullOrWhiteSpace(request.Link) ? null : request.Link;

        creating = true;

        try
        {
            await ActivityService.CreateActivityAsync(TripId, request);
            Navigation.NavigateTo($"/trips/{TripId}/activities");

        }
        catch (Exception)
        {
            error = "We couldn't create your activity. Try again.";
        }
        finally
        {
            creating = false;
        }
    }
}
