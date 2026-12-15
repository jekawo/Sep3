using System.Text.Json.Serialization;

namespace Tagalong.Contracts;

/// <summary>Where a direct invite stands. Sent as "Pending", "Accepted" and so on in JSON.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<InviteStatus>))]
public enum InviteStatus
{
    /// <summary>Not answered yet and still valid: the client shows Accept and Decline.</summary>
    Pending,

    Accepted,

    Declined,

    /// <summary>Never answered, and past its expiry date.</summary>
    Expired
}
