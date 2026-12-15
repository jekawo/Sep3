namespace Tagalong.Contracts;

/// <summary>
/// What part of a trip's data changed. Clients only drop the cached responses for that part.
/// A value a client does not know (from a newer server) makes it drop everything.
/// </summary>
public enum LiveScope
{
    /// <summary>The trip itself or its members, and so everything about the trip.</summary>
    Trip,
    Activities,
    Expenses,
    Budget,
    Contacts,
    Attachments
}
