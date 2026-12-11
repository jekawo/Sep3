using System.Net;

namespace Tagalong.Client.Helpers;

/// <summary>
/// A request the WebApi refused. It is an <see cref="HttpRequestException"/>, so code that only
/// looks at the status code keeps working, and it also keeps the WebApi's explanation.
/// </summary>
public class ApiException(string? detail, HttpStatusCode statusCode)
    : HttpRequestException(detail ?? $"The request failed with status {(int)statusCode}.", null, statusCode)
{
    /// <summary>The WebApi's explanation, e.g. "Person not found: bobb". Null when it gave none.</summary>
    public string? Detail { get; } = detail;
}
