namespace Tagalong.Client.Components.Layout;

public enum NavSection
{
    Trips,
    Activities,
    Emergency
    Account
}

public static class NavSections
{
    public static NavSection Get(string relativePath)
    {
        var path = relativePath.Split('?', '#')[0];

        var segments = path.Split(
            '/',
            StringSplitOptions.RemoveEmptyEntries);

        if (segments.Any(s =>
                s.Equals("emergency",
                    StringComparison.OrdinalIgnoreCase)))
        {
            return NavSection.Emergency;
        }

        return segments.Any(s =>
            s.Equals("activities",
                StringComparison.OrdinalIgnoreCase))
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.FirstOrDefault()?.Equals("account", StringComparison.OrdinalIgnoreCase) == true)
            return NavSection.Account;

        return segments.Any(s => s.Equals("activities", StringComparison.OrdinalIgnoreCase))
            ? NavSection.Activities
            : NavSection.Trips;
    }
}