using System.Globalization;
using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Request;
using WebApi.Models.Trips;
using Proto = Tagalong.Grpc;

namespace WebApi.Extensions;

/// <summary>
/// Translates between our models and the generated gRPC types. In the proto messages a text
/// cannot be null, so an empty string means "no value". Dates and times travel as text.
/// </summary>
public static class ProtoMappingExtensions
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm:ss";

    // travel_booking.proto sends times without seconds.
    private const string TravelTimeFormat = "HH:mm";

    extension(Proto.Trip trip)
    {
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public Trip ToModel() => new(
            trip.Id,
            trip.Title,
            NullIfEmpty(trip.Description),
            NullIfEmpty(trip.Destination),
            ParseDate(trip.StartDate),
            ParseDate(trip.EndDate),
            // "Has..." is generated for optional fields, to tell "not set" apart from 0.
            trip.HasBudget ? (decimal)trip.Budget : null,
            trip.CreatedBy,
            trip.Members.Select(member => new Participant(member.UserId, member.Username)).ToList());
    }

    extension(TripUpdate trip)
    {
        /// <summary>Maps to the gRPC message sent to the data server.</summary>
        public Proto.UpdateTripRequest ToProto(long userId)
        {
            var request = new Proto.UpdateTripRequest
            {
                RequestingUserId = userId,
                TripId = trip.TripId,
                Title = trip.Title,
                Destination = trip.Destination ?? string.Empty,
                StartDate = trip.StartDate is { } start ? Format(start) : string.Empty,
                EndDate = trip.EndDate is { } end ? Format(end) : string.Empty
            };

            if (trip.Budget is { } budget)
            {
                request.Budget = (double)budget;
            }

            return request;
        }
    }

    extension(TripCreation trip)
    {
        /// <summary>Maps to the gRPC message sent to the data server.</summary>
        public Proto.CreateTripRequest ToProto()
        {
            var request = new Proto.CreateTripRequest
            {
                RequestingUserId = trip.CreatorId,
                Title = trip.Title,
                Description = trip.Description ?? string.Empty,
                Destination = trip.Destination ?? string.Empty,
                StartDate = trip.StartDate is { } start ? Format(start) : string.Empty,
                EndDate = trip.EndDate is { } end ? Format(end) : string.Empty
            };

            if (trip.Budget is { } budget)
            {
                request.Budget = (double)budget;
            }

            return request;
        }
    }

    extension(Proto.Activity activity)
    {
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public TripActivity ToModel() => new()
        {
            Id = activity.Id,
            TripId = activity.TripId,
            Title = activity.Title,
            Description = NullIfEmpty(activity.Description),
            Link = NullIfEmpty(activity.Link),
            Date = ParseDate(activity.Date),
            StartTime = ParseTime(activity.StartTime),
            EndTime = ParseTime(activity.EndTime),
            Location = NullIfEmpty(activity.Location),
            PricePerPerson = activity.HasPricePerPerson ? (decimal)activity.PricePerPerson : null,
            Category = NullIfEmpty(activity.Category),
            SuggestedBy = new Participant(activity.CreatedBy, activity.CreatedByUsername, activity.CreatedByDeleted)
        };
    }

    extension(Proto.ActivityWithVotes activity)
    {
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public TripActivity ToModel()
        {
            var model = activity.Activity.ToModel();
            model.Upvoters = activity.Votes.Votes
                .Where(vote => vote.Value == Proto.VoteValue.Up)
                .Select(vote => new Participant(vote.UserId, vote.Username))
                .ToList();

            return model;
        }
    }

    extension(ActivityCreation activity)
    {
        /// <summary>Maps to the gRPC message sent to the data server.</summary>
        public Proto.CreateActivityRequest ToProto(long userId)
        {
            var request = new Proto.CreateActivityRequest
            {
                RequestingUserId = userId,
                TripId = activity.TripId,
                Title = activity.Title,
                Description = activity.Description ?? string.Empty,
                Link = activity.Link ?? string.Empty,
                Date = activity.Date is { } date ? Format(date) : string.Empty,
                StartTime = activity.StartTime is { } start ? Format(start) : string.Empty,
                EndTime = activity.EndTime is { } end ? Format(end) : string.Empty,
                Location = activity.Location ?? string.Empty,
                Category = activity.Category ?? string.Empty
            };

            if (activity.PricePerPerson is { } price)
            {
                request.PricePerPerson = (double)price;
            }

            return request;
        }
    }

    extension(Proto.Expense expense)
    {
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public TripExpense ToModel() => new(
            expense.Id,
            expense.TripId,
            expense.Title,
            // The data server stores exact amounts; (decimal) of the double gives back the 2 decimals.
            (decimal)expense.Amount,
            ToContract(expense.SplitType),
            // An expense always has a date.
            DateOnly.ParseExact(expense.Date, DateFormat, CultureInfo.InvariantCulture),
            new Participant(expense.PaidBy, expense.PaidByName, expense.PaidByDeleted),
            expense.CreatedBy,
            expense.Edited,
            expense.Participants
                .Select(share => new ExpenseShare(new Participant(share.UserId, share.Name), (decimal)share.Share))
                .ToList(),
            expense.CreatedByDeleted);
    }

    extension(ExpenseCreation expense)
    {
        /// <summary>Maps to the gRPC message sent to the data server.</summary>
        public Proto.CreateExpenseRequest ToProto(long userId) => new()
        {
            RequestingUserId = userId,
            TripId = expense.TripId,
            Title = expense.Title,
            Amount = (double)expense.Amount,
            SplitType = ToProto(expense.SplitType),
            Date = Format(expense.Date),
            PaidBy = expense.PaidBy,
            // A repeated field is read-only, so its items are added with a collection initializer.
            Shares =
            {
                expense.Shares.Select(share =>
                    new Proto.ParticipantShare { UserId = share.Key, Share = (double)share.Value })
            }
        };
    }

    extension(ExpenseUpdate expense)
    {
        /// <summary>Maps to the gRPC message sent to the data server.</summary>
        public Proto.UpdateExpenseRequest ToProto(long userId) => new()
        {
            RequestingUserId = userId,
            ExpenseId = expense.ExpenseId,
            Title = expense.Title,
            Amount = (double)expense.Amount,
            SplitType = ToProto(expense.SplitType),
            Date = Format(expense.Date),
            PaidBy = expense.PaidBy,
            Shares =
            {
                expense.Shares.Select(share =>
                    new Proto.ParticipantShare
                    {
                        UserId = share.Key,
                        Share = (double)share.Value
                    })
            }
        };
    }

    extension(StayBookingCreation stay)
{
    /// <summary>Maps to the gRPC message sent to the data server.</summary>
    public Proto.CreateStayBookingRequest ToProto(long userId)
    {
        var request = new Proto.CreateStayBookingRequest
        {
            RequestingUserId = userId,
            TripId = stay.TripId,
            Name = stay.Name,
            Address = stay.Address ?? string.Empty,
            CheckIn = Format(stay.CheckIn),
            CheckOut = Format(stay.CheckOut),
            Reference = stay.Reference ?? string.Empty,
            Comment = stay.Comment ?? string.Empty,
            GuestIds = { stay.GuestIds }
        };

        if (stay.Price is { } price)
        {
            request.Price = (double)price;
        }

        return request;
    }
}

extension(StayBookingUpdate stay)
{
    /// <summary>Maps to the gRPC message sent to the data server.</summary>
    public Proto.UpdateStayBookingRequest ToProto(long userId)
    {
        var request = new Proto.UpdateStayBookingRequest
        {
            RequestingUserId = userId,
            BookingId = stay.StayId,
            Name = stay.Name,
            Address = stay.Address ?? string.Empty,
            CheckIn = Format(stay.CheckIn),
            CheckOut = Format(stay.CheckOut),
            Reference = stay.Reference ?? string.Empty,
            Comment = stay.Comment ?? string.Empty,
            GuestIds = { stay.GuestIds }
        };

        if (stay.Price is { } price)
        {
            request.Price = (double)price;
        }

        return request;
    }
}

extension(Proto.StayBooking stay)
{
    /// <summary>Maps the gRPC message to the WebApi's model.</summary>
    public StayBooking ToModel() => new()
    {
        Id = stay.Id,
        TripId = stay.TripId,
        Name = stay.Name,
        Address = NullIfEmpty(stay.Address),
        CheckIn = DateOnly.ParseExact(
            stay.CheckIn, DateFormat, CultureInfo.InvariantCulture),
        CheckOut = DateOnly.ParseExact(
            stay.CheckOut, DateFormat, CultureInfo.InvariantCulture),
        Reference = NullIfEmpty(stay.Reference),
        Price = stay.HasPrice ? (decimal)stay.Price : null,
        Comment = NullIfEmpty(stay.Comment),
        CreatedBy = new Participant(stay.CreatedBy, stay.CreatedByName, stay.CreatedByDeleted),
        Guests = stay.Guests
            .Select(guest => new Participant(guest.UserId, guest.Name))
            .ToList()
    };
}
    extension(TripActivity activity)
    {
        /// <summary>Maps to the gRPC message sent to the data server.</summary>
        public Proto.UpdateActivityRequest ToProto(long userId)
        {
            var request = new Proto.UpdateActivityRequest
            {
                RequestingUserId = userId,
                ActivityId = activity.Id,
                Title = activity.Title,
                Description = activity.Description ?? string.Empty,
                Link = activity.Link ?? string.Empty,
                Date = activity.Date is { } date ? Format(date) : string.Empty,
                StartTime = activity.StartTime is { } start ? Format(start) : string.Empty,
                EndTime = activity.EndTime is { } end ? Format(end) : string.Empty,
                Location = activity.Location ?? string.Empty,
                Category = activity.Category ?? string.Empty
            };

            if (activity.PricePerPerson is { } price)
            {
                request.PricePerPerson = (double)price;
            }

            return request;
        }
    }
    extension(Proto.InviteLink link)
    {
        
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public InviteLink ToModel() =>
            new(link.Id, link.TripId, link.Token, link.ExpiresAt.ToDateTime(), link.WrappedTripKey);
    }

    extension(Proto.DirectInvite invite)
    {
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public DirectInvite ToModel() =>
            new(invite.Id, invite.TripId, invite.Recipient, invite.ExpiresAt.ToDateTime());
    }

    
    extension(Proto.PendingInvite invite)
    {
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public PendingInvite ToModel() => new(
            invite.Id,
            invite.Trip.ToModel(),
            new Participant(invite.InvitedById, invite.InvitedByUsername),
            invite.Recipient,
            invite.CreatedAt.ToDateTime(),
            invite.ExpiresAt.ToDateTime());
    }

    extension(Proto.TravelBooking booking)
    {
        /// <summary>Maps the gRPC message to the WebApi's model.</summary>
        public TripTravelBooking ToModel() => new(
            booking.Id,
            booking.TripId,
            ToContract(booking.Kind),
            ToContract(booking.Transport),
            booking.FromPlace,
            NullIfEmpty(booking.ToPlace),
            // A travel booking always has a date.
            DateOnly.ParseExact(booking.Date, DateFormat, CultureInfo.InvariantCulture),
            ParseTime(booking.DepartureTime),
            ParseTime(booking.ArrivalTime),
            NullIfEmpty(booking.Place),
            NullIfEmpty(booking.Reference),
            NullIfEmpty(booking.Comment),
            new Participant(booking.CreatedBy, booking.CreatedByName, booking.CreatedByDeleted),
            booking.Travellers.Select(traveller => new Participant(traveller.UserId, traveller.Name)).ToList());
    }

    extension(TravelBookingDetails details)
    {
        /// <summary>Maps travel booking details to the request that creates the booking.</summary>
        public Proto.CreateTravelBookingRequest ToCreateProto(long userId, long tripId) => new()
        {
            RequestingUserId = userId,
            TripId = tripId,
            Kind = ToProto(details.Kind),
            Transport = ToProto(details.Transport),
            FromPlace = details.From,
            ToPlace = details.To ?? string.Empty,
            Date = Format(details.Date),
            DepartureTime = FormatTravelTime(details.DepartureTime),
            ArrivalTime = FormatTravelTime(details.ArrivalTime),
            Place = details.Place ?? string.Empty,
            Reference = details.Reference ?? string.Empty,
            Comment = details.Comment ?? string.Empty,
            TravellerIds = { details.TravellerIds }
        };

        /// <summary>Maps travel booking details to the request that updates the booking.</summary>
        public Proto.UpdateTravelBookingRequest ToUpdateProto(long userId, long bookingId) => new()
        {
            RequestingUserId = userId,
            BookingId = bookingId,
            Kind = ToProto(details.Kind),
            Transport = ToProto(details.Transport),
            FromPlace = details.From,
            ToPlace = details.To ?? string.Empty,
            Date = Format(details.Date),
            DepartureTime = FormatTravelTime(details.DepartureTime),
            ArrivalTime = FormatTravelTime(details.ArrivalTime),
            Place = details.Place ?? string.Empty,
            Reference = details.Reference ?? string.Empty,
            Comment = details.Comment ?? string.Empty,
            TravellerIds = { details.TravellerIds }
        };
    }

    // The generated C# enums drop the TRAVEL_KIND_ / TRANSPORT_TYPE_ prefix, e.g. Proto.TransportType.Train.
    private static Proto.TravelKind ToProto(TravelKind kind) => kind switch
    {
        TravelKind.Booking => Proto.TravelKind.Booking,
        TravelKind.Agreement => Proto.TravelKind.Agreement,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown travel kind.")
    };

    private static TravelKind ToContract(Proto.TravelKind kind) => kind switch
    {
        Proto.TravelKind.Booking => TravelKind.Booking,
        Proto.TravelKind.Agreement => TravelKind.Agreement,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown travel kind.")
    };

    private static Proto.TransportType ToProto(TransportType transport) => transport switch
    {
        TransportType.Train => Proto.TransportType.Train,
        TransportType.Flight => Proto.TransportType.Flight,
        TransportType.Bus => Proto.TransportType.Bus,
        TransportType.Car => Proto.TransportType.Car,
        TransportType.Ferry => Proto.TransportType.Ferry,
        TransportType.Walk => Proto.TransportType.Walk,
        TransportType.Other => Proto.TransportType.Other,
        _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, "Unknown transport type.")
    };

    private static TransportType ToContract(Proto.TransportType transport) => transport switch
    {
        Proto.TransportType.Train => TransportType.Train,
        Proto.TransportType.Flight => TransportType.Flight,
        Proto.TransportType.Bus => TransportType.Bus,
        Proto.TransportType.Car => TransportType.Car,
        Proto.TransportType.Ferry => TransportType.Ferry,
        Proto.TransportType.Walk => TransportType.Walk,
        Proto.TransportType.Other => TransportType.Other,
        _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, "Unknown transport type.")
    };

    private static string FormatTravelTime(TimeOnly? time) =>
        time?.ToString(TravelTimeFormat, CultureInfo.InvariantCulture) ?? string.Empty;

    private static Proto.SplitType ToProto(SplitType splitType) => splitType switch
    {
        SplitType.Total => Proto.SplitType.Total,
        SplitType.PerPerson => Proto.SplitType.PerPerson,
        _ => throw new ArgumentOutOfRangeException(nameof(splitType), splitType, "Unknown split type.")
    };

    private static SplitType ToContract(Proto.SplitType splitType) => splitType switch
    {
        Proto.SplitType.Total => SplitType.Total,
        Proto.SplitType.PerPerson => SplitType.PerPerson,
        _ => throw new ArgumentOutOfRangeException(nameof(splitType), splitType, "Unknown split type.")
    };

    private static string? NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;

    // InvariantCulture keeps the format the same regardless of the server's language settings.
    private static string Format(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static string Format(TimeOnly time) => time.ToString(TimeFormat, CultureInfo.InvariantCulture);

    private static DateOnly? ParseDate(string value) => string.IsNullOrEmpty(value)
        ? null
        : DateOnly.ParseExact(value, DateFormat, CultureInfo.InvariantCulture);

    // The data server may leave out the seconds, so no exact format is required.
    private static TimeOnly? ParseTime(string value) => string.IsNullOrEmpty(value)
        ? null
        : TimeOnly.Parse(value, CultureInfo.InvariantCulture);
}


