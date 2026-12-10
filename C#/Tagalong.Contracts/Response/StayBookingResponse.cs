namespace Tagalong.Contracts.Response;

public record StayBookingResponse(
    long Id,
    long TripId,
    string Name,
    string? Address,
    DateOnly CheckIn,
    DateOnly CheckOut,
    string? Reference,
    decimal? Price,
    string? Comment,
    UserSummaryResponse CreatedBy,
    IReadOnlyList<UserSummaryResponse> Guests);