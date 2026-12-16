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

public partial class VoteButton : ComponentBase
{
    /// <summary>Total number of votes on the activity (including yours if you voted).</summary>
    [Parameter] public int Count { get; set; }

    /// <summary>true = the logged-in user has voted → filled cherry "Voted" state.</summary>
    [Parameter] public bool HasVoted { get; set; }

    /// <summary>Disable while the vote is being saved, so a double click doesn't vote twice.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>Called on click. The parent decides: vote if not voted, remove the vote if voted.</summary>
    [Parameter] public EventCallback OnToggle { get; set; }
}
