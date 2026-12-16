namespace WearDiary.Application.Common.Errors;

public enum AppErrorCode
{
    ValidationFailed = 400,
    Unauthorized = 401,
    Forbidden = 403,
    NotFound = 404,
    Conflict = 409,
    TooManyRequests = 429,
    InternalError = 500,
    ServiceUnavailable = 503
}

public class ApplicationLayerException : Exception
{
    public AppErrorCode ErrorCode { get; }
    public string MachineCode { get; }

    public ApplicationLayerException(AppErrorCode errorCode, string machineCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
        MachineCode = machineCode;
    }

    public ApplicationLayerException(AppErrorCode errorCode, string message)
        : this(errorCode, "application.error", message)
    {
    }
}

public sealed class RequestValidationException : ApplicationLayerException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base(AppErrorCode.ValidationFailed, "validation.failed", "One or more validation errors occurred.")
    {
        Errors = errors;
    }
}
