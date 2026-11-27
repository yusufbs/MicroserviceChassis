using Microservice.Platform.Hosting.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Microservice.Platform.Hosting.Observability;

public static class OpenTelemetryExtensions
{
    public static IServiceCollection AddMicroserviceObservability(
        this IServiceCollection services,
        MicroserviceOptions options)
    {
        if (!options.Observability.EnableOpenTelemetry)
        {
            return services;
        }

        var resourceBuilder = ResourceBuilder.CreateDefault()
            .AddService(
                serviceName: options.ServiceInfo.ServiceName,
                serviceVersion: options.ServiceInfo.ServiceVersion,
                serviceInstanceId: options.ServiceInfo.InstanceId)
            .AddAttributes(new Dictionary<string, object>
            {
                ["deployment.environment"] = options.ServiceInfo.Environment
            });

        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation(opts =>
                    {
                        opts.RecordException = true;
                    })
                    .AddHttpClientInstrumentation(opts =>
                    {
                        opts.RecordException = true;
                    })
                    .AddSource(options.ServiceInfo.ServiceName);

                if (options.Observability.EnableOtlpExporter && !string.IsNullOrWhiteSpace(options.Observability.OtlpEndpoint))
                {
                    tracing.AddOtlpExporter(otlp =>
                    {
                        otlp.Endpoint = new Uri(options.Observability.OtlpEndpoint);
                    });
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .SetResourceBuilder(resourceBuilder)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(options.ServiceInfo.ServiceName);

                if (options.Observability.EnableOtlpExporter && !string.IsNullOrWhiteSpace(options.Observability.OtlpEndpoint))
                {
                    metrics.AddOtlpExporter(otlp =>
                    {
                        otlp.Endpoint = new Uri(options.Observability.OtlpEndpoint);
                    });
                }
            });

        return services;
    }
}
