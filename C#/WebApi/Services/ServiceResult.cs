namespace WebApi.Services;

/// <summary>Outcome of a service operation. Controllers translate it to an HTTP status code.</summary>
public enum ServiceStatus
{
    Success,
    NotFound,
    Forbidden,
    Conflict,
    Invalid
}

// Services return this instead of HTTP responses or exceptions for expected failures,
// which keeps HTTP knowledge in the controllers.
public record ServiceResult(ServiceStatus Status, string? Error = null)
{
    public bool Succeeded => Status == ServiceStatus.Success;

    /// <summary>The operation succeeded.</summary>
    public static ServiceResult Success() => new(ServiceStatus.Success);
    /// <summary>The thing asked for does not exist.</summary>
    public static ServiceResult NotFound(string error) => new(ServiceStatus.NotFound, error);
    /// <summary>The caller may not do this.</summary>
    public static ServiceResult Forbidden() => new(ServiceStatus.Forbidden);
    /// <summary>The request clashes with the current state.</summary>
    public static ServiceResult Conflict(string error) => new(ServiceStatus.Conflict, error);
    /// <summary>The request is not valid.</summary>
    public static ServiceResult Invalid(string error) => new(ServiceStatus.Invalid, error);
}

/// <summary>A service result that carries a value when it succeeded.</summary>
public record ServiceResult<T> : ServiceResult
{
    private ServiceResult(ServiceStatus status, T? value, string? error) : base(status, error)
    {
        Value = value;
    }

    /// <summary>Set when the result succeeded.</summary>
    public T? Value { get; }

    // Lets a method returning ServiceResult<T> simply "return value;" when it succeeds.
    public static implicit operator ServiceResult<T>(T value) => new(ServiceStatus.Success, value, null);

    /// <summary>Carries another result's failure over to this value type.</summary>
    public static ServiceResult<T> Failure(ServiceResult failure) => new(failure.Status, default, failure.Error);
}
