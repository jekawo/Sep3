using Microsoft.AspNetCore.Components;

namespace Tagalong.Client.Components.Pages.Dev.Examples;

/// <summary>Component gallery examples for SplitParticipantRow.</summary>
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
