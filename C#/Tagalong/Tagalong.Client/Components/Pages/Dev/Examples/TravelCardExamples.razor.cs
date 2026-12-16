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

public partial class TravelCardExamples : ComponentBase
{
    private static readonly UserSummaryDto me = new() { Id = 1, Name = "Katalina Haritova" };
    private static readonly UserSummaryDto emre = new() { Id = 2, Name = "Emre Kekec" };
    private static readonly UserSummaryDto jesper = new() { Id = 4, Name = "Jesper Wohlgemuth" };
    private static readonly UserSummaryDto hatice = new() { Id = 3, Name = "Hatice Cevirici" };
    private static readonly UserSummaryDto rumeysa = new() { Id = 5, Name = "Rumeysa Erdogan" };

    private record Item(string Caption, TravelBookingDto Travel, bool Edit = true);

    private string? lastEdit;

    // The same cards as the M-25 mockup, plus a few edge cases
    private readonly List<Item> items = new()
    {
        new("Booking with times, place, comment and reference",
            new TravelBookingDto
            {
                Id = 1, Kind = TravelKind.Booking, Transport = TransportType.Train,
                From = "Copenhagen H", To = "Berlin Hbf", Date = new(2026, 12, 4),
                DepartureTime = new(7, 42), ArrivalTime = new(14, 31),
                Place = "Platform 5 · Car 12, seats 41–44", Reference = "DSB-4471",
                Comment = "Bring your passport, we cross the border.",
                CreatedBy = me, Travellers = new() { me, emre, jesper },
            }),

        new("Agreement without To → \"Meet at …\", added by someone else",
            new TravelBookingDto
            {
                Id = 2, Kind = TravelKind.Agreement, Transport = TransportType.Walk,
                From = "Copenhagen H", Date = new(2026, 12, 4), DepartureTime = new(7, 10),
                Place = "Main hall, under the big clock", Comment = "Grab coffee for the train first.",
                CreatedBy = emre, Travellers = new() { me, emre, jesper },
            }),

        new("Agreement with To and one time → \"Meet 09:30\", added by you",
            new TravelBookingDto
            {
                Id = 3, Kind = TravelKind.Agreement, Transport = TransportType.Walk,
                From = "Hotel Adlon", To = "Brandenburger Tor", Date = new(2026, 12, 5),
                DepartureTime = new(9, 30), Place = "Hotel lobby, by the main entrance",
                Comment = "We walk together, about 15 min.",
                CreatedBy = me, Travellers = new() { me, emre, jesper }
            }),

        new("Booking with 5 travellers (+1",
            new TravelBookingDto
            {
                Id = 4, Kind = TravelKind.Booking, Transport = TransportType.Flight,
                From = "BER", To = "CPH", Date = new(2026, 12, 7),
                DepartureTime = new(18, 5), ArrivalTime = new(19, 10),
                Place = "Terminal 1 · Gate opens 17:20", Reference = "SK1678",
                CreatedBy = emre, Travellers = new() { emre, hatice, jesper, rumeysa, me },
            }),

        new("Bare minimum: no time, place, comment, files – and no pencil",
            new TravelBookingDto
            {
                Id = 5, Kind = TravelKind.Booking, Transport = TransportType.Bus,
                From = "Alexanderplatz", To = "Potsdam", Date = new(2026, 12, 6),
                CreatedBy = hatice, Travellers = new() { hatice }
            },
            Edit: false)
    };
}
