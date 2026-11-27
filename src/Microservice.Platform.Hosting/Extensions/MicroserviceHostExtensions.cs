using Microservice.Platform.Hosting.Api;
using Microservice.Platform.Hosting.Configuration;
using Microservice.Platform.Hosting.Correlation;
using Microservice.Platform.Hosting.Exceptions;
using Microservice.Platform.Hosting.Health;
using Microservice.Platform.Hosting.Logging;
using Microservice.Platform.Hosting.Observability;
using Microservice.Platform.Hosting.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;

namespace Microservice.Platform.Hosting.Extensions;

public static class MicroserviceHostExtensions
{
    /// <summary>
    /// Bootstraps an ASP.NET Core WebApplication with the complete microservice chassis.
    /// Sets up Serilog, OpenTelemetry, Correlation IDs, ProblemDetails exception handling,
    /// HealthChecks, OpenAPI & Scalar, Resilience, and Security.
    /// </summary>
    public static MicroserviceChassisBuilder AddMicroserviceChassis(
        this WebApplicationBuilder builder,
        Action<MicroserviceChassisBuilder>? configureChassis = null)
    {
        // 1. Bind and validate Options
        var options = new MicroserviceOptions();
        var configSection = builder.Configuration.GetSection(MicroserviceOptions.SectionName);
        configSection.Bind(options);

        builder.Services.AddOptions<MicroserviceOptions>()
            .Bind(configSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton<IValidateOptions<MicroserviceOptions>, MicroserviceOptionsValidator>();

        // 2. Setup Serilog
        if (options.Observability.EnableSerilog)
        {
            builder.Host.UseSerilog((context, services, loggerConfiguration) =>
            {
                loggerConfiguration.ConfigureMicroserviceLogging(options);
            });
        }

        // 3. Setup Correlation tracking
        builder.Services.AddSingleton<ICorrelationContextAccessor, CorrelationContextAccessor>();
        builder.Services.AddTransient<CorrelationIdDelegatingHandler>();

        // 4. Setup Exception Handling (RFC 7807 ProblemDetails)
        if (options.Api.EnableProblemDetails)
        {
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        }

        // 5. Setup Health Checks
        builder.Services.AddHealthChecks();

        // 6. Setup OpenTelemetry (Traces & Metrics)
        builder.Services.AddMicroserviceObservability(options);

        // 7. Setup Security (JWT Bearer)
        builder.Services.AddMicroserviceSecurity(options);

        // 8. Setup API Standards (Versioning & OpenAPI)
        builder.Services.AddMicroserviceApiStandards(options);

        var chassisBuilder = new MicroserviceChassisBuilder(builder.Services, builder.Configuration, options);
        configureChassis?.Invoke(chassisBuilder);

        return chassisBuilder;
    }

    /// <summary>
    /// Configures the ASP.NET Core middleware pipeline for the microservice instance.
    /// </summary>
    public static WebApplication UseMicroserviceChassis(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<MicroserviceOptions>>().Value;

        // Correlation ID header middleware (must be early in pipeline)
        app.UseMiddleware<CorrelationIdMiddleware>();

        // Exception handler middleware (returns RFC 7807 ProblemDetails)
        if (options.Api.EnableProblemDetails)
        {
            app.UseExceptionHandler();
        }

        // Authentication & Authorization
        if (options.Security.Enabled)
        {
            app.UseAuthentication();
            app.UseAuthorization();
        }

        // Health Checks
        app.MapMicroserviceHealthChecks();

        // OpenAPI & Scalar API reference documentation
        app.UseMicroserviceApiDocs(options);

        return app;
    }

    /// <summary>
    /// Bootstraps a headless Worker / Background service with the microservice chassis
    /// (Logging, OpenTelemetry, HealthChecks, Correlation, Messaging).
    /// </summary>
    public static MicroserviceChassisBuilder AddMicroserviceWorkerChassis(
        this IHostApplicationBuilder builder,
        Action<MicroserviceChassisBuilder>? configureChassis = null)
    {
        var options = new MicroserviceOptions();
        var configSection = builder.Configuration.GetSection(MicroserviceOptions.SectionName);
        configSection.Bind(options);

        builder.Services.AddOptions<MicroserviceOptions>()
            .Bind(configSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton<IValidateOptions<MicroserviceOptions>, MicroserviceOptionsValidator>();

        if (options.Observability.EnableSerilog)
        {
            Log.Logger = new LoggerConfiguration()
                .ConfigureMicroserviceLogging(options)
                .CreateLogger();

            builder.Services.AddSerilog();
        }

        builder.Services.AddSingleton<ICorrelationContextAccessor, CorrelationContextAccessor>();
        builder.Services.AddTransient<CorrelationIdDelegatingHandler>();
        builder.Services.AddHealthChecks();
        builder.Services.AddMicroserviceObservability(options);

        var chassisBuilder = new MicroserviceChassisBuilder(builder.Services, builder.Configuration, options);
        configureChassis?.Invoke(chassisBuilder);

        return chassisBuilder;
    }
}
