using System.Net.Http.Headers;

namespace Microservice.Platform.Hosting.Correlation;

public sealed class CorrelationIdDelegatingHandler : DelegatingHandler
{
    private readonly ICorrelationContextAccessor _correlationAccessor;

    public CorrelationIdDelegatingHandler(ICorrelationContextAccessor correlationAccessor)
    {
        _correlationAccessor = correlationAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var correlationId = _correlationAccessor.CorrelationId;
        if (!string.IsNullOrWhiteSpace(correlationId) && !request.Headers.Contains(CorrelationIdMiddleware.CorrelationHeaderKey))
        {
            request.Headers.Add(CorrelationIdMiddleware.CorrelationHeaderKey, correlationId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
