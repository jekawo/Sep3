using Tagalong.Contracts.DTOs;
using Tagalong.Contracts.Response;
using WebApi.Models.Trips;
using WebApi.Models.User;
using Tagalong.Contracts.DTOs;

namespace WebApi.Extensions;

/// <summary>Translates our models into what the API sends to the client.</summary>
public static class ResponseMappingExtensions
{
    extension(User user)
    {
        // Never includes the password hash or salt.
        public UserResponse ToResponse() => new(user.Id, user.Username, user.Email, user.Name);
    }

    extension(TripTravelBooking booking)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public TravelBookingDto ToResponse() => new()
        {
            Id = (int)booking.Id,
            TripId = (int)booking.TripId,
            Kind = booking.Kind,
            Transport = booking.Transport,
            From = booking.From,
            To = booking.To,
            Date = booking.Date,
            DepartureTime = booking.DepartureTime,
            ArrivalTime = booking.ArrivalTime,
            Place = booking.Place,
            Reference = booking.Reference,
            Comment = booking.Comment,
            CreatedBy = ToUserSummary(booking.CreatedBy),
            Travellers = booking.Travellers.Select(ToUserSummary).ToList()
        };
    }

    private static UserSummaryDto ToUserSummary(Participant participant) =>
        new() { Id = (int)participant.Id, Name = participant.Name, IsDeleted = participant.IsDeleted };

    extension(Participant participant)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public UserSummaryResponse ToResponse() => new(participant.Id, participant.Name, participant.IsDeleted);
    }

    extension(Trip trip)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public TripResponse ToResponse() => new(
            trip.Id,
            trip.Title,
            trip.Description,
            trip.Destination,
            trip.StartDate,
            trip.EndDate,
            trip.Budget,
            trip.OrganizerId,
            trip.Participants.Select(participant => participant.ToResponse()).ToList());
    }

    extension(TripActivity activity)
    {
        /// <param name="userId">The calling user, used to tell whether they have voted.</param>
        public ActivityResponse ToResponse(long userId) => new(
            activity.Id,
            activity.TripId,
            activity.Title,
            activity.Description,
            activity.Link,
            activity.Date,
            activity.StartTime,
            activity.EndTime,
            activity.Location,
            activity.PricePerPerson,
            activity.Category,
            activity.SuggestedBy.ToResponse(),
            activity.Upvoters.Count,
            activity.Upvoters.Any(voter => voter.Id == userId),
            activity.Upvoters.Select(voter => voter.ToResponse()).ToList());
    }

    extension(TripExpense expense)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public ExpenseResponse ToResponse() => new(
            expense.Id,
            expense.TripId,
            expense.Title,
            expense.Amount,
            expense.SplitType,
            expense.Date,
            expense.PaidBy.ToResponse(),
            expense.CreatedBy,
            expense.Edited,
            expense.Shares
                .Select(share => new ExpenseShareResponse(share.Participant.ToResponse(), share.Share))
                .ToList(),
            expense.CreatedByDeleted);
    }

    extension(InviteLink link)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public InviteLinkResponse ToResponse() => new(link.Id, link.TripId, link.Token, link.ExpiresAt);
    }

    extension(DirectInvite invite)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public DirectInviteResponse ToResponse() =>
            new(invite.Id, invite.TripId, invite.Recipient, invite.ExpiresAt);
    }

    extension(PendingInvite invite)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public PendingInviteResponse ToResponse() => new(
            invite.Id,
            invite.Trip.ToResponse(),
            invite.InvitedBy.ToResponse(),
            invite.Recipient,
            // Only open invitations are listed, so the status is always the same.
            "Pending",
            invite.CreatedAt,
            invite.ExpiresAt);
    }
    
    extension(StayBooking stay)
    {
        /// <summary>Maps to the form returned to the client.</summary>
        public StayBookingResponse ToResponse() => new(
            stay.Id,
            stay.TripId,
            stay.Name,
            stay.Address,
            stay.CheckIn,
            stay.CheckOut,
            stay.Reference,
            stay.Price,
            stay.Comment,
            stay.CreatedBy.ToResponse(),
            stay.Guests.Select(guest => guest.ToResponse()).ToList());
    }
}
