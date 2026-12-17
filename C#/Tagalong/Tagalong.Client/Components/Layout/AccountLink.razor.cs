using Microsoft.AspNetCore.Components;
using Tagalong.Client.Services.Interfaces;

namespace Tagalong.Client.Components.Layout;

/// <summary>Link to the account page showing the user's avatar.</summary>
public partial class AccountLink : ComponentBase
{
    public AccountLink(IAccountService accountService)
    {
        this.accountService = accountService;
    }

    /// <summary>The username from the login token, shown until the full name has loaded.</summary>
    [Parameter] public string? Username { get; set; }

    /// <summary>Set it to show this name without calling the API (used by the component gallery).</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>true = only the avatar (mobile top bar), false = the full card (sidebar).</summary>
    [Parameter] public bool Compact { get; set; }

    /// <summary>Highlights the card while you are on the Account page.</summary>
    [Parameter] public bool Active { get; set; }

    private readonly IAccountService accountService;

    private string? fullName;

    private string DisplayName =>
        !string.IsNullOrWhiteSpace(Name) ? Name
        : !string.IsNullOrWhiteSpace(fullName) ? fullName
        : Username ?? "";

    protected override async Task OnInitializedAsync()
    {
        if (!string.IsNullOrWhiteSpace(Name))
            return;

        // The token only carries the username, so ask the API for the real name.
        try
        {
            var me = await accountService.GetMeAsync();
            fullName = me.Name;
        }
        catch (Exception)
        {
            // Keep showing the username – the card should never break the layout.
        }
    }
}
