using System.Globalization;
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

public partial class SplitParticipantRow : ComponentBase
{
    /// <summary>The person's name.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>true for the logged-in user – shows the "You" avatar and "(you)" after the name.</summary>
    [Parameter] public bool IsYou { get; set; }

    /// <summary>Is this person part of the split?</summary>
    [Parameter] public bool Checked { get; set; }

    /// <summary>Called with the new value when the row is clicked.</summary>
    [Parameter] public EventCallback<bool> CheckedChanged { get; set; }

    /// <summary>This person's share of the amount. Only shown when the row is checked.</summary>
    [Parameter] public decimal? Share { get; set; }

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private Task Toggle(ChangeEventArgs e) =>
        CheckedChanged.InvokeAsync(e.Value is bool b ? b : !Checked);
}
