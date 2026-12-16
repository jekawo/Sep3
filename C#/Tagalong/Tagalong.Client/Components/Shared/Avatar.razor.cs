using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Pages.Dev.Examples;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class Avatar : ComponentBase
{
    [Parameter, EditorRequired] public string Name { get; set; } = "";
    [Parameter] public bool IsYou { get; set; }
    [Parameter] public bool Small { get; set; }

    /// <summary>The big cherry avatar on the Account page.</summary>
    [Parameter] public bool Large { get; set; }

    // "Rumeysa Erdogan" → "RE", "Emre" → "E"
    // title attribute shows the full name when you hover over an avatar
    private string Initials =>
        string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(p => char.ToUpperInvariant(p[0])));
}
