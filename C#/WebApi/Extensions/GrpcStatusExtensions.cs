using Grpc.Core;

namespace WebApi.Extensions;

/// <summary>Translates the data server's gRPC status codes to HTTP status codes.</summary>
public static class GrpcStatusExtensions
{
    extension(StatusCode status)
    {
        /// <summary>
        /// The HTTP status for an error from the data server, or null for errors the client cannot
        /// do anything about. Those get the normal 500 handling.
        /// </summary>
        public int? ToHttpStatus() => status switch
        {
            StatusCode.NotFound => StatusCodes.Status404NotFound,
            StatusCode.PermissionDenied => StatusCodes.Status403Forbidden,
            StatusCode.AlreadyExists => StatusCodes.Status409Conflict,
            StatusCode.InvalidArgument => StatusCodes.Status422UnprocessableEntity,
            // For example an expired invite: the request is fine, but no longer possible.
            StatusCode.FailedPrecondition => StatusCodes.Status409Conflict,
            // Someone else changed the same data at the same time; the client can try again.
            StatusCode.Aborted => StatusCodes.Status409Conflict,
            StatusCode.Unimplemented => StatusCodes.Status501NotImplemented,
            // Resource limit exceeded, e.g. the maximum of 10 attachments per booking.
            StatusCode.ResourceExhausted => StatusCodes.Status429TooManyRequests,
            // The data server cannot be reached.
            StatusCode.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => null
            
            
        };
    }
}
