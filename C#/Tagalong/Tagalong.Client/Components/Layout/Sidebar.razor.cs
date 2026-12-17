using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Tagalong.Client.Services;

namespace Tagalong.Client.Components.Layout;

/// <summary>Navigation sidebar on wide screens.</summary>
public partial class Sidebar : IDisposable
{
    public Sidebar(NavigationManager nav, SelectedTripState state)
    {
        Nav = nav ?? throw new ArgumentNullException(nameof(nav));
        State = state ?? throw new ArgumentNullException(nameof(state));
    }

    public NavigationManager Nav { get; }
    public SelectedTripState State { get; }

    private NavSection Section => NavSections.Get(Nav.ToBaseRelativePath(Nav.Uri));

    private bool TripsActive => Section == NavSection.Trips;

    private bool ActivitiesActive => Section == NavSection.Activities;

    private bool BudgetActive => Section == NavSection.Budget;
    private bool AccountActive => Section == NavSection.Account;
    private bool BookingsActive => Section == NavSection.Bookings;
    private bool NotificationsActive => Section == NavSection.Notifications;

    // Same fallback: "/bookings" picks the trip itself.
    private string BookingsHref =>
        State.SelectedTripId is int id ? $"trips/{id}/bookings" : "bookings";

    // Falls back to "/activities" (which picks the trip itself) until a trip is known.
    private string ActivitiesHref =>
        State.SelectedTripId is int id ? $"trips/{id}/activities" : "activities";

    // Same fallback: "/budget" picks the trip itself.
    private string BudgetHref =>
        State.SelectedTripId is int id ? $"trips/{id}/budget" : "budget";

    protected override void OnInitialized()
    {
        State.OnChange += HandleChange;
        Nav.LocationChanged += HandleLocationChanged;
    }

    private void HandleChange() => InvokeAsync(StateHasChanged);
    private void HandleLocationChanged(object? sender, LocationChangedEventArgs e) => InvokeAsync(StateHasChanged);

    public void Dispose()
    {
        State.OnChange -= HandleChange;
        Nav.LocationChanged -= HandleLocationChanged;
    }
    private bool EmergencyActive =>
        Section == NavSection.Emergency;

    private string EmergencyHref =>
        State.SelectedTripId is int id
            ? $"trips/{id}/emergency"
            : "emergency";
}
