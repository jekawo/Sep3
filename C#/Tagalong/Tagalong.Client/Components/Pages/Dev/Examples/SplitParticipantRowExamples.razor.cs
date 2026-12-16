using System.Net.Http;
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

namespace Tagalong.Client.Components.Pages.Dev.Examples;

public partial class SplitParticipantRowExamples : ComponentBase
{
    private const decimal Amount = 620m;

    private class Person
    {
        public required string Name { get; init; }
        public bool IsYou { get; init; }
        public bool Checked { get; set; }
    }

    private readonly List<Person> people = new()
    {
        new() { Name = "Rumeysa Erdogan", IsYou = true, Checked = true },
        new() { Name = "Emre Kekec", Checked = true },
        new() { Name = "Katalina Haritova", Checked = true },
        new() { Name = "Hatice Cevirici" },
        new() { Name = "Jesper Wohlgemuth" }
    };

    private decimal? EachShare
    {
        get
        {
            var n = people.Count(p => p.Checked);
            return n == 0 ? null : Math.Round(Amount / n, 2);
        }
    }

    private decimal? ShareFor(Person p) => p.Checked ? EachShare : null;
}
