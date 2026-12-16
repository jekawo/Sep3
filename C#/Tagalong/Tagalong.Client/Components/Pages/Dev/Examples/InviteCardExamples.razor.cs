using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using Tagalong.Client;
using Tagalong.Client.Components.Layout;
using Tagalong.Client.Components.Shared;
using Tagalong.Client.Helpers;
using Tagalong.Client.Models;
using Tagalong.Client.Services;
using Tagalong.Contracts;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

public partial class InviteCardExamples : ComponentBase
{
    private List<PendingInviteResponse> invites = new();

    protected override void OnInitialized() => Reset();

    private void Reset()
    {
        var now = DateTime.UtcNow;

        invites = new()
        {
            new PendingInviteResponse(
                Id: 1,
                Trip: new TripResponse(
                    Id: 3,
                    Title: "Weekend i København",
                    Description: null,
                    Destination: "København, Danmark",
                    StartDate: new DateOnly(2027, 6, 12),
                    EndDate: new DateOnly(2027, 6, 14),
                    Budget: null,
                    OrganizerId: 1,
                    Participants: new List<UserSummaryResponse>
                    {
                        new UserSummaryResponse(1, "Katalina Haritova")
                    }),
                InvitedBy: new UserSummaryResponse(1, "Katalina"),
                InvitedEmailOrUsername: "you@example.com",
                Status: "Pending",
                CreatedAt: now,
                ExpiresAt: now.AddDays(7)),

            new PendingInviteResponse(
                Id: 2,
                Trip: new TripResponse(
                    Id: 4,
                    Title: "En meget lang turnavn der skal kunne wrappe pænt",
                    Description: null,
                    Destination: null,
                    StartDate: null,
                    EndDate: null,
                    Budget: null,
                    OrganizerId: 2,
                    Participants: new List<UserSummaryResponse>
                    {
                        new UserSummaryResponse(2, "Emre Kekec")
                    }),
                InvitedBy: new UserSummaryResponse(2, "Emre"),
                InvitedEmailOrUsername: "you@example.com",
                Status: "Pending",
                CreatedAt: now,
                ExpiresAt: now.AddDays(7))
        };
    }
}
