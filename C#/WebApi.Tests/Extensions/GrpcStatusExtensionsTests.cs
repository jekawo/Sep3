using Grpc.Core;
using WebApi.Extensions;

namespace WebApi.Tests.Extensions;

/// <summary>Tests for GrpcStatusExtensions.</summary>
public class GrpcStatusExtensionsTests
{
    [Theory]
    [InlineData(StatusCode.NotFound, 404)]
    [InlineData(StatusCode.PermissionDenied, 403)]
    [InlineData(StatusCode.AlreadyExists, 409)]
    [InlineData(StatusCode.InvalidArgument, 422)]
    [InlineData(StatusCode.FailedPrecondition, 409)]
    [InlineData(StatusCode.Unimplemented, 501)]
    [InlineData(StatusCode.Unavailable, 503)]
    public void ToHttpStatus_MapsKnownErrors(StatusCode status, int expected) =>
        Assert.Equal(expected, status.ToHttpStatus());

    // Null means the error is left to the normal 500 handling.
    [Theory]
    [InlineData(StatusCode.Internal)]
    [InlineData(StatusCode.Unknown)]
    [InlineData(StatusCode.OK)]
    public void ToHttpStatus_ReturnsNullForOtherStatuses(StatusCode status) =>
        Assert.Null(status.ToHttpStatus());
}
