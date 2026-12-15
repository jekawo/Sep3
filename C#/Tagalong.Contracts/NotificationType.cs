namespace Tagalong.Contracts;

/// <summary>The codes stored in a notification's type. Add new ones here, so clients can match on them.</summary>
public static class NotificationType
{
    public const string InviteReceived = "InviteReceived";
    public const string ExpenseAdded = "ExpenseAdded";

    /// <summary>The user joined a trip. Created as read, since the user did it themselves.</summary>
    public const string TripJoined = "TripJoined";

    /// <summary>
    /// The organizer deleted a trip the user was on. It has no trip id, since notifications
    /// that point at a trip are removed with it.
    /// </summary>
    public const string TripDeleted = "TripDeleted";
    public const string ActivityAdded = "ActivityAdded";
    public const string StayBookingAdded = "StayBookingAdded";
    public const string TravelBookingAdded = "TravelBookingAdded";
    public const string ActivityUpdated = "ActivityUpdated";
    public const string StayBookingUpdated = "StayBookingUpdated";
    public const string TravelBookingUpdated = "TravelBookingUpdated";
}
