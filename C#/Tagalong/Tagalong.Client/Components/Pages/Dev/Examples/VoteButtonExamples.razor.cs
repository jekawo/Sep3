using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

/// <summary>Component gallery examples for VoteButton.</summary>
public partial class VoteButtonExamples : ComponentBase
{
    private int count = 3;
    private bool hasVoted;

    private void Toggle()
    {
        hasVoted = !hasVoted;
        count += hasVoted ? 1 : -1;
    }
}
