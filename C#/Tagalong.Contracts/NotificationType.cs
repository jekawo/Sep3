namespace Tagalong.Contracts;

/// <summary>The codes stored in a notification's type. Add new ones here, so clients can match on them.</summary>
public static class NotificationType
{
    public const string InviteReceived = "InviteReceived";
    public const string ExpenseAdded = "ExpenseAdded";
    public const string ActivityAdded = "ActivityAdded";
    public const string StayBookingAdded = "StayBookingAdded";
    public const string TravelBookingAdded = "TravelBookingAdded";
    public const string ActivityUpdated = "ActivityUpdated";
    public const string StayBookingUpdated = "StayBookingUpdated";
    public const string TravelBookingUpdated = "TravelBookingUpdated";
}
