using Tagalong.Contracts.DTOs;

namespace WebApi.Models.Trips;

// Named TripTravelBooking to avoid clashing with the generated gRPC TravelBooking.
public record TripTravelBooking(
    long Id,
    long TripId,
    TravelKind Kind,
    TransportType Transport,
    string From,
    string? To,
    DateOnly Date,
    TimeOnly? DepartureTime,
    TimeOnly? ArrivalTime,
    string? Place,
    string? Reference,
    string? Comment,
    Participant CreatedBy,
    IReadOnlyList<Participant> Travellers);

public record TravelBookingDetails(
    TravelKind Kind,
    TransportType Transport,
    string From,
    string? To,
    DateOnly Date,
    TimeOnly? DepartureTime,
    TimeOnly? ArrivalTime,
    string? Place,
    string? Reference,
    string? Comment,
    IReadOnlyList<long> TravellerIds);
