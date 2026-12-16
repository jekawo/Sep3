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

public partial class ContactRow : ComponentBase
{
    /// <summary>The contact's name.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>Phone number with country code, e.g. "+45 12 34 56 78".</summary>
    [Parameter, EditorRequired] public string Phone { get; set; } = "";

    /// <summary>e.g. "Mother", "Partner" (optional).</summary>
    [Parameter] public string? Relation { get; set; }

    /// <summary>false = no Call button / number on the right (the phone is still shown under the name).</summary>
    [Parameter] public bool ShowCall { get; set; } = true;

    /// <summary>true = the number on the right on every screen size, no Call button.</summary>
    [Parameter] public bool NumberOnRight { get; set; }

    // "tel:+4512345678" – spaces removed so every phone can dial it
    private string TelHref => "tel:" + string.Concat(Phone.Where(c => !char.IsWhiteSpace(c)));
}
