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

public partial class CreateTrip : ComponentBase
{
    public CreateTrip(NavigationManager navigation, ITripService tripService)
    {
        Navigation = navigation;
        TripService = tripService;
    }

    private readonly NavigationManager Navigation;
    private readonly ITripService TripService;

    private TripRequest request = new();
    private bool creating = false;
    private string? error;

    private async Task CreateTripAsync()
    {
        creating = true;
        error = null;
        try
        {
            await TripService.CreateTripAsync(request);
            Navigation.NavigateTo("/trips");

        }
        catch (Exception)
        {
            error = "We couldn't create your trip. Try again.";
        }
        finally
        {
            creating = false;
        }
    }
}
