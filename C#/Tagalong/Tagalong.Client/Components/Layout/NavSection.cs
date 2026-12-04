namespace Tagalong.Client.Components.Layout;

public enum NavSection
{
    Trips,
    Activities,
    Budget,
    Emergency,
    Account
}

public static class NavSections
{
    public static NavSection Get(string relativePath)
    {
        var path = relativePath.Split('?', '#')[0];

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(s => s.Equals("activities", StringComparison.OrdinalIgnoreCase)))
            return NavSection.Activities;

        if(segments.Any(s => s.Equals("budget", StringComparison.OrdinalIgnoreCase)))
            return NavSection.Budget;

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