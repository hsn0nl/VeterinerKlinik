namespace VeterinerKlinik.Web.Services.Common;

public enum ServiceErrorCode
{
    None = 0,
    NotFound = 1,
    Forbidden = 2,
    ValidationError = 3,
    Conflict = 4
}

public class ServiceResult
{
    public bool Success { get; protected init; }
    public string? ErrorMessage { get; protected init; }
    public ServiceErrorCode ErrorCode { get; protected init; }

    public static ServiceResult Ok() => new() { Success = true };

    public static ServiceResult Fail(ServiceErrorCode code, string message) =>
        new() { Success = false, ErrorCode = code, ErrorMessage = message };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private init; }

    public static ServiceResult<T> Ok(T data) => new() { Success = true, Data = data };

    public new static ServiceResult<T> Fail(ServiceErrorCode code, string message) =>
        new() { Success = false, ErrorCode = code, ErrorMessage = message };
}
