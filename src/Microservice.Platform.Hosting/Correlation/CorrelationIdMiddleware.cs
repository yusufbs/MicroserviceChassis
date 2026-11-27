using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Serilog.Context;

namespace Microservice.Platform.Hosting.Correlation;

public sealed class CorrelationIdMiddleware
{
    public const string CorrelationHeaderKey = "X-Correlation-ID";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ICorrelationContextAccessor correlationAccessor)
    {
        if (!context.Request.Headers.TryGetValue(CorrelationHeaderKey, out StringValues headerValues) ||
            string.IsNullOrWhiteSpace(headerValues.FirstOrDefault()))
        {
            correlationAccessor.CorrelationId = Guid.NewGuid().ToString("D");
        }
        else
        {
            correlationAccessor.CorrelationId = headerValues.First()!;
        }

        context.Response.Headers.Append(CorrelationHeaderKey, correlationAccessor.CorrelationId);

        // Enrich OpenTelemetry Activity if available
        var activity = Activity.Current;
        if (activity != null)
        {
            activity.SetTag("correlation.id", correlationAccessor.CorrelationId);
        }

        // Enrich Serilog LogContext
        using (LogContext.PushProperty("CorrelationId", correlationAccessor.CorrelationId))
        {
            await _next(context);
        }
    }
}
