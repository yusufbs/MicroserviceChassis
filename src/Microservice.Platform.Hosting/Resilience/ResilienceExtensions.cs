using Microservice.Platform.Hosting.Configuration;
using Microservice.Platform.Hosting.Correlation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Microservice.Platform.Hosting.Resilience;

public static class ResilienceExtensions
{
    public static IHttpClientBuilder AddResilientHttpClient<TClient, TImplementation>(
        this IServiceCollection services,
        MicroserviceOptions options,
        Action<HttpClient>? configureClient = null)
        where TClient : class
        where TImplementation : class, TClient
    {
        services.AddTransient<CorrelationIdDelegatingHandler>();

        var builder = services.AddHttpClient<TClient, TImplementation>(client =>
        {
            configureClient?.Invoke(client);
        })
        .AddHttpMessageHandler<CorrelationIdDelegatingHandler>();

        if (options.Resilience.EnableStandardResilience)
        {
            builder.AddStandardResilienceHandler(resilience =>
            {
                // Retry policy
                resilience.Retry.MaxRetryAttempts = options.Resilience.MaxRetryAttempts;
                resilience.Retry.Delay = TimeSpan.FromMilliseconds(options.Resilience.BaseDelayMs);
                resilience.Retry.BackoffType = DelayBackoffType.Exponential;
                resilience.Retry.UseJitter = true;

                // Circuit Breaker policy
                resilience.CircuitBreaker.FailureRatio = options.Resilience.CircuitBreakerFailureRatio;
                resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
                resilience.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(options.Resilience.CircuitBreakerDurationSeconds);

                // Timeout policy
                resilience.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(options.Resilience.TimeoutSeconds);
                resilience.AttemptTimeout.Timeout = TimeSpan.FromSeconds(Math.Min(options.Resilience.TimeoutSeconds, 10));
            });
        }

        return builder;
    }
}
