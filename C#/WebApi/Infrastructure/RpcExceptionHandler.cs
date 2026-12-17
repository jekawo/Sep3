using Grpc.Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Infrastructure;

/// <summary>Turns errors from the data server into the matching HTTP response.</summary>
public class RpcExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    /// <summary>Turns gRPC errors from the data server into problem responses with a matching status code.</summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not RpcException rpcException ||
            rpcException.StatusCode.ToHttpStatus() is not { } status)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                // Messages for 5xx errors can hold internal details such as server addresses.
                Detail = status < StatusCodes.Status500InternalServerError ? rpcException.Status.Detail : null
            }
        });
    }
}
