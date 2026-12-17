using Microsoft.AspNetCore.Components;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Pages;

/// <summary>Form for creating a trip.</summary>
public partial class CreateTrip : ComponentBase
{
    public CreateTrip(NavigationManager navigation, ITripService tripService)
    {
        Navigation = navigation;
        TripService = tripService;
    }

    private readonly NavigationManager Navigation;
    private readonly ITripService TripService;

    private readonly TripRequest request = new();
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
