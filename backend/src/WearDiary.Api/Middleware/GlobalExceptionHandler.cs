using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WearDiary.Application.Common.Errors;
using WearDiary.Domain.Exceptions;

namespace WearDiary.Api.Middleware;

public sealed class GlobalExceptionHandler(
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;

        ProblemDetails problemDetails = exception switch
        {
            RequestValidationException validationEx => new ValidationProblemDetails(
                validationEx.Errors.ToDictionary(k => k.Key, v => v.Value))
            {
                Type = "https://weardiary.app/errors/validation",
                Title = "Validation Failed",
                Status = StatusCodes.Status400BadRequest,
                Detail = validationEx.Message,
                Instance = httpContext.Request.Path
            },
            DomainException domainEx => new ProblemDetails
            {
                Type = $"https://weardiary.app/errors/{domainEx.Code}",
                Title = "Domain Rule Violation",
                Status = StatusCodes.Status400BadRequest,
                Detail = domainEx.Message,
                Instance = httpContext.Request.Path
            },
            ApplicationLayerException appEx => new ProblemDetails
            {
                Type = $"https://weardiary.app/errors/{appEx.MachineCode}",
                Title = "Request Could Not Be Processed",
                Status = (int)appEx.ErrorCode,
                Detail = appEx.Message,
                Instance = httpContext.Request.Path
            },
            OperationCanceledException => new ProblemDetails
            {
                Type = "https://weardiary.app/errors/cancelled",
                Title = "Request Cancelled",
                Status = 499,
                Detail = "The request was cancelled.",
                Instance = httpContext.Request.Path
            },
            _ => new ProblemDetails
            {
                Type = "https://weardiary.app/errors/internal",
                Title = "An unexpected error occurred.",
                Status = StatusCodes.Status500InternalServerError,
                // Never expose exception messages, stack traces, secrets, connection strings, or paths in non-dev environments.
                Detail = environment.IsDevelopment()
                    ? "Unexpected server error. Check the trace identifier."
                    : "An internal server error occurred. Please reference the traceId when contacting support.",
                Instance = httpContext.Request.Path
            }
        };

        var machineCode = exception switch
        {
            DomainException domainEx => domainEx.Code,
            ApplicationLayerException appEx => appEx.MachineCode,
            OperationCanceledException => "request.cancelled",
            _ => "internal.error"
        };
        problemDetails.Extensions["code"] = machineCode;
        problemDetails.Extensions["traceId"] = traceId;

        if ((problemDetails.Status ?? 500) >= 500)
        {
            logger.LogError("Unhandled {ExceptionType} for TraceId {TraceId}", exception.GetType().Name, traceId);
        }
        else
        {
            logger.LogWarning("Handled application error {Status} for TraceId {TraceId}", problemDetails.Status, traceId);
        }

        httpContext.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }
}
