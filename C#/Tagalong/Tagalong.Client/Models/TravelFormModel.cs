using System.ComponentModel.DataAnnotations;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;

namespace Tagalong.Client.Models;

/// <summary>What the Add travel / Edit travel form (M-28, M-29) edits.</summary>
public class TravelFormModel
{
    // The switch always has one option selected, so this is not nullable.
    public TravelKind Kind { get; set; } = TravelKind.Booking;

    // Nullable, so the select can start on "Choose" and show an error if nothing is picked.
    [Required(ErrorMessage = "Choose how you travel.")]
    public TransportType? Transport { get; set; }

    [Required(ErrorMessage = "Enter where you start or meet.")]
    [MaxLength(120, ErrorMessage = "Keep it under 120 characters.")]
    public string From { get; set; } = string.Empty;

    [MaxLength(120, ErrorMessage = "Keep it under 120 characters.")]
    public string? To { get; set; }

    [Required(ErrorMessage = "Choose a date.")]
    public DateOnly? Date { get; set; }

    public TimeOnly? DepartureTime { get; set; }
    public TimeOnly? ArrivalTime { get; set; }

    [MaxLength(200, ErrorMessage = "Keep it under 200 characters.")]
    public string? Place { get; set; }

    [MaxLength(60, ErrorMessage = "Keep it under 60 characters.")]
    public string? Reference { get; set; }

    [MaxLength(500, ErrorMessage = "Keep it under 500 characters.")]
    public string? Comment { get; set; }

    [MinLength(1, ErrorMessage = "Choose at least one person who is travelling.")]
    public List<int> TravellerIds { get; set; } = new();

    /// <summary>Fills the form from a saved booking (Edit travel).</summary>
    public static TravelFormModel FromTravel(TravelBookingDto travel) => new()
    {
        Kind = travel.Kind,
        Transport = travel.Transport,
        From = travel.From,
        To = travel.To,
        Date = travel.Date,
        DepartureTime = travel.DepartureTime,
        ArrivalTime = travel.ArrivalTime,
        Place = travel.Place,
        Reference = travel.Reference,
        Comment = travel.Comment,
        TravellerIds = travel.Travellers.Select(t => t.Id).ToList()
    };

    /// <summary>Only call this after the form is valid.</summary>
    public CreateTravelBookingRequest ToRequest() => Fill(new CreateTravelBookingRequest());

    /// <summary>The request that saves the form as changes to a travel booking.</summary>
    public UpdateTravelBookingRequest ToUpdateRequest() => Fill(new UpdateTravelBookingRequest());

    private T Fill<T>(T request) where T : CreateTravelBookingRequest
    {
        request.Kind = Kind;
        request.Transport = Transport;
        request.From = From.Trim();
        request.To = Clean(To);
        request.Date = Date;
        request.DepartureTime = DepartureTime;
        request.ArrivalTime = ArrivalTime;
        request.Place = Clean(Place);
        // An agreement has no booking reference, even if one was typed before switching.
        request.Reference = Kind == TravelKind.Booking ? Clean(Reference) : null;
        request.Comment = Clean(Comment);
        request.TravellerIds = TravellerIds.Select(id => (long)id).ToList();
        return request;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

/// <summary>A file picked in the form but not uploaded yet – it is uploaded when the form is saved.</summary>
public class PendingFile
{
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
}
