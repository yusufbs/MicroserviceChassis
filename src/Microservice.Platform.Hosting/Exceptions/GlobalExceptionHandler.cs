using System.Diagnostics;
using System.Net;
using Microservice.Platform.Hosting.Correlation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Microservice.Platform.Hosting.Exceptions;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly ICorrelationContextAccessor _correlationAccessor;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        ICorrelationContextAccessor correlationAccessor)
    {
        _logger = logger;
        _correlationAccessor = correlationAccessor;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = _correlationAccessor.CorrelationId;
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        var (statusCode, title, errorCode, extensions) = MapException(exception);

        _logger.LogError(
            exception,
            "Unhandled exception occurred. StatusCode: {StatusCode}, ErrorCode: {ErrorCode}, CorrelationId: {CorrelationId}",
            statusCode,
            errorCode,
            correlationId);

        var problemDetails = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["errorCode"] = errorCode;
        problemDetails.Extensions["correlationId"] = correlationId;
        problemDetails.Extensions["traceId"] = traceId;

        if (extensions != null)
        {
            foreach (var kvp in extensions)
            {
                problemDetails.Extensions[kvp.Key] = kvp.Value;
            }
        }

        httpContext.Response.StatusCode = (int)statusCode;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    private static (HttpStatusCode StatusCode, string Title, string ErrorCode, IDictionary<string, object?>? Extensions) MapException(Exception exception)
    {
        return exception switch
        {
            ValidationException valEx => (
                HttpStatusCode.BadRequest,
                "Validation Error",
                valEx.ErrorCode,
                new Dictionary<string, object?> { ["errors"] = valEx.Errors }),

            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                "Not Found",
                notFoundEx.ErrorCode,
                null),

            ConflictException conflictEx => (
                HttpStatusCode.Conflict,
                "Conflict",
                conflictEx.ErrorCode,
                null),

            MicroserviceException msEx => (
                msEx.StatusCode,
                "Application Error",
                msEx.ErrorCode,
                null),

            UnauthorizedAccessException => (
                HttpStatusCode.Unauthorized,
                "Unauthorized",
                "UNAUTHORIZED_ACCESS",
                null),

            _ => (
                HttpStatusCode.InternalServerError,
                "An unexpected internal error occurred.",
                "INTERNAL_SERVER_ERROR",
                null)
        };
    }
}
