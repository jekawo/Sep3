namespace Tagalong.Contracts.Request;

/// <summary>An invite link is not addressed to anyone: whoever has it can join the trip.</summary>
public class CreateInviteLinkRequest
{
    public long TripId { get; set; }

    /// <summary>How long the link works. 7 days when left out.</summary>
    public int? ValidDays { get; set; }
}

/// <summary>The token of the invite link to accept.</summary>
public class AcceptInviteLinkRequest
{
    public string Token { get; set; } = string.Empty;
}

/// <summary>A direct invite shows up in the recipient's pending list.</summary>
public class CreateDirectInviteRequest
{
    public long TripId { get; set; }

    /// <summary>Emails or usernames. Each one gets its own invite.</summary>
    public List<string> Recipients { get; set; } = [];

    /// <summary>How long the invites can be answered. 7 days when left out.</summary>
    public int? ValidDays { get; set; }
}
