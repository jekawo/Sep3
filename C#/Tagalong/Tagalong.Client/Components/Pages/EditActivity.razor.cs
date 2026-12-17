using Microsoft.AspNetCore.Components;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

/// <summary>Form for changing an activity.</summary>
public partial class EditActivity : ComponentBase
{
    public EditActivity(IActivityService activityService, NavigationManager navigation)
    {
        ActivityService = activityService;
        Navigation = navigation;
    }

    private readonly IActivityService ActivityService;
    private readonly NavigationManager Navigation;

    [Parameter] public int TripId { get; set; }
    [Parameter] public int ActivityId { get; set; }

    private UpdateActivityRequest request = new();

    private bool loading = true;
    private bool loaded;
    private bool saving;
    private bool deleting;
    private bool showDeleteDialog;
    private string? error;

    private readonly string[] categories =
    {
        "Sightseeing",
        "Food",
        "Nightlife",
        "Outdoor",
        "Culture"
    };

    protected override async Task OnParametersSetAsync()
    {
        loading = true;
        loaded = false;
        error = null;
        showDeleteDialog = false;

        try
        {
            ActivityDto activity =
                await ActivityService.GetActivityByIdAsync(ActivityId);

            if (activity.TripId != TripId)
            {
                error = "This activity does not belong to this trip.";
                return;
            }

            request = new UpdateActivityRequest
            {
                Name = activity.Name,
                Description = activity.Description,
                Link = activity.Link,
                Date = activity.Date,
                StartTime = activity.StartTime,
                EndTime = activity.EndTime,
                Location = activity.Location,
                PricePerPerson = activity.PricePerPerson,
                Category = activity.Category
            };

            loaded = true;
        }
        catch (Exception)
        {
            error = "We couldn't load the activity.";
        }
        finally
        {
            loading = false;
        }
    }

    private void SelectCategory(string category)
    {
        request.Category = request.Category == category
            ? null
            : category;
    }

    private async Task UpdateActivityAsync()
    {
        if (saving || deleting || !loaded)
            return;

        error = null;

        if (!string.IsNullOrWhiteSpace(request.Link))
        {
            if (!Uri.TryCreate(request.Link, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp
                    && uri.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrWhiteSpace(uri.Host))
            {
                error = "Please enter a valid link starting with http:// or https://.";
                return;
            }
        }

        if (request.StartTime > request.EndTime)
        {
            error = "End time cannot be before start time.";
            return;
        }

        request.Link = string.IsNullOrWhiteSpace(request.Link)
            ? null
            : request.Link;

        request.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description;

        saving = true;

        try
        {
            await ActivityService.UpdateActivityAsync(ActivityId, request);

            Navigation.NavigateTo($"/trips/{TripId}/activities");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            error = "Only the creator can edit this activity.";
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
        {
            error = "Please check the activity details.";
        }
        catch (Exception)
        {
            error = "We couldn't update your activity. Try again.";
        }
        finally
        {
            saving = false;
        }
    }

    private async Task DeleteActivityAsync()
    {
        showDeleteDialog = false;

        if (saving || deleting || !loaded)
            return;

        deleting = true;
        error = null;

        try
        {
            await ActivityService.DeleteActivityAsync(TripId, ActivityId);

            Navigation.NavigateTo($"/trips/{TripId}/activities");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            error = "Only the creator can delete this activity.";
        }
        catch (Exception)
        {
            error = "We couldn't delete the activity. Try again.";
        }
        finally
        {
            deleting = false;
        }
    }
}
