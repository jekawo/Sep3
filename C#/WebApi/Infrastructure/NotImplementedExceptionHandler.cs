using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Infrastructure;

/// <summary>Reports unfinished functionality as 501 Not Implemented instead of 500.</summary>
public class NotImplementedExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    /// <summary>Answers 501 Not Implemented for features that are not built yet.</summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        // Returning false means "not handled", so the exception gets the normal error handling.
        if (exception is not NotImplementedException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status501NotImplemented;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status501NotImplemented,
                Detail = exception.Message
            }
        });
    }
}
