using Microsoft.AspNetCore.Components;
using Tagalong.Client.Components.Layout;

namespace Tagalong.Client.Helpers;

/// <summary>
/// Lets a page's back link go to the page you came from.
/// A link adds "?from=/the/current/path" (see <see cref="WithFrom"/>),
/// and <see cref="Resolve"/> turns that into a link back with a readable label.
/// </summary>
public static class BackLinks
{
    /// <summary>"account/emergency-contacts" → "account/emergency-contacts?from=%2Ftrips%2F5%2Femergency"</summary>
    public static string WithFrom(string href, NavigationManager nav)
    {
        var current = "/" + nav.ToBaseRelativePath(nav.Uri).Split('?', '#')[0];
        var separator = href.Contains('?') ? '&' : '?';
        return $"{href}{separator}from={Uri.EscapeDataString(current)}";
    }

    /// <summary>
    /// The link back: to "from" when it is a path in this app, otherwise to the page's own default.
    /// </summary>
    public static (string Href, string Label) Resolve(string? from, string fallbackHref, string fallbackLabel)
    {
        if (!IsLocal(from))
            return (fallbackHref, fallbackLabel);

        return (from!, LabelFor(from!));
    }

    // Only paths inside this app: "/trips/5" is fine, "https://…", "//evil.com" and "/\evil.com" are not.
    // Without this check anyone could send a link whose back button leads to another site.
    public static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url)
        && url.StartsWith('/')
        && !url.StartsWith("//")
        && !url.StartsWith("/\\");

    private static string LabelFor(string path) => NavSections.Get(path) switch
    {
        NavSection.Activities => "Activities",
        NavSection.Budget => "Budget",
        NavSection.Emergency => "Emergency",
        NavSection.Account => "Account",
        _ => "My trips"
    };
}
