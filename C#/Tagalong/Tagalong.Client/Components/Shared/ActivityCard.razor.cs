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
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Components.Shared;

public partial class ActivityCard : ComponentBase
{
    // ----- Parameters -----

    /// <summary>The activity to show.</summary>
    [Parameter, EditorRequired] public ActivityDto Activity { get; set; } = default!;

    /// <summary>The logged-in user's id – used to show "You" first and to know if you voted.</summary>
    [Parameter, EditorRequired] public int CurrentUserId { get; set; }

    /// <summary>Figma: Overlap = Yes. The page works this out by comparing the trip's activity times.</summary>
    [Parameter] public bool HasOverlap { get; set; }

    /// <summary>Show the location · price line (hidden by default to keep the list calm).</summary>
    [Parameter] public bool ShowDetails { get; set; }

    /// <summary>true while the vote is being saved – disables the VoteButton.</summary>
    [Parameter] public bool IsVoting { get; set; }

    /// <summary>Called when the VoteButton is clicked. The page votes or removes the vote.</summary>
    [Parameter] public EventCallback OnToggleVote { get; set; }

    /// <summary>Show the "Edit" link in the header (e.g. only for the person who suggested it).</summary>
    [Parameter] public bool ShowEdit { get; set; }

    /// <summary>Called when "Edit" is clicked. The page decides what to open.</summary>
    [Parameter] public EventCallback OnEdit { get; set; }


    // ----- Helpers -----

    private const int MaxAvatars = 4;

    private List<UserSummaryDto> Voters => Activity.Voters ?? new();

    /// Worked out from the voter list, so it is also right after a live SignalR update.
    private bool HasVoted => Voters.Any(v => v.Id == CurrentUserId);

    /// You first (only if you voted), then everyone else in the order the API sent them.
    private List<UserSummaryDto> OrderedVoters =>
        Voters.OrderBy(v => v.Id == CurrentUserId ? 0 : 1).ToList();

    /// "You + 3 voted", "You voted", "3 voted", "No votes yet"
    private string VotesLabel
    {
        get
        {
            var count = Activity.VoteCount;
            if (HasVoted)
                return count > 1 ? $"You + {count - 1} voted" : "You voted";
            return count == 0 ? "No votes yet" : $"{count} voted";
        }
    }

    private string SuggestedByText =>
        Activity.SuggestedBy.Id == CurrentUserId ? "you" : Activity.SuggestedBy.Name;

    private string? When => ActivityFormatting.When(Activity);
    private string? Details => ActivityFormatting.Details(Activity);
}
