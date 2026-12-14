namespace Tagalong.Contracts;

/// <summary>What changed for one user, as opposed to a trip. Only append new values.</summary>
public enum UserScope
{
    /// <summary>The user's pending direct invites.</summary>
    Invites,

    /// <summary>The list of trips the user is a member of.</summary>
    Trips,

    /// <summary>The user's notifications: a new one, or some marked as read.</summary>
    Notifications
}
