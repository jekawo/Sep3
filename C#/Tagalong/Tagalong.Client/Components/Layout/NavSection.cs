namespace Tagalong.Client.Components.Layout;

/// <summary>Maps an address to the navigation section to highlight.</summary>
public enum NavSection
{
    Trips,
    Activities,
    Budget,
    Bookings,
    Emergency,
    Notifications,
    Account
}

public static class NavSections
{
    public static NavSection Get(string relativePath)
    {
        var path = relativePath.Split('?', '#')[0];

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.FirstOrDefault()?.Equals("notifications", StringComparison.OrdinalIgnoreCase) == true)
            return NavSection.Notifications;

        if (segments.Any(s => s.Equals("activities", StringComparison.OrdinalIgnoreCase)))
            return NavSection.Activities;

        if(segments.Any(s => s.Equals("budget", StringComparison.OrdinalIgnoreCase)))
            return NavSection.Budget;

        if (segments.Any(s => s.Equals("bookings", StringComparison.OrdinalIgnoreCase)))
            return NavSection.Bookings;

        if (segments.Any(s =>
                s.Equals("emergency",
                    StringComparison.OrdinalIgnoreCase)))
        {
            return NavSection.Emergency;
        }
        if (segments.FirstOrDefault()?.Equals("account", StringComparison.OrdinalIgnoreCase) == true)
            return NavSection.Account;

        return segments.Any(s => s.Equals("activities", StringComparison.OrdinalIgnoreCase))
            ? NavSection.Activities
            : NavSection.Trips;
    }
}