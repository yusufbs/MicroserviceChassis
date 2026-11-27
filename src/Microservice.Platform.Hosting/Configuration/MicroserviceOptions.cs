using System.ComponentModel.DataAnnotations;

namespace Microservice.Platform.Hosting.Configuration;

/// <summary>
/// Root configuration options for the microservice instance.
/// Typically bound from the "Microservice" configuration section.
/// </summary>
public sealed class MicroserviceOptions
{
    public const string SectionName = "Microservice";

    [Required]
    public ServiceInfoOptions ServiceInfo { get; set; } = new();

    public ObservabilityOptions Observability { get; set; } = new();

    public ResilienceOptions Resilience { get; set; } = new();

    public SecurityOptions Security { get; set; } = new();

    public MessagingOptions Messaging { get; set; } = new();

    public ApiOptions Api { get; set; } = new();
}

public sealed class ServiceInfoOptions
{
    [Required(ErrorMessage = "ServiceName is required for microservice identification.")]
    public string ServiceName { get; set; } = "UnknownService";

    public string ServiceVersion { get; set; } = "1.0.0";

    public string Environment { get; set; } = "Development";

    public string InstanceId { get; set; } = Guid.NewGuid().ToString("N")[..8];
}

public sealed class ObservabilityOptions
{
    public bool EnableOpenTelemetry { get; set; } = true;

    public bool EnableOtlpExporter { get; set; } = false;

    public string OtlpEndpoint { get; set; } = "http://localhost:4317";

    public bool EnableSerilog { get; set; } = true;

    public bool EnableConsoleSink { get; set; } = true;

    public bool EnableFileSink { get; set; } = false;

    public string FileLogPath { get; set; } = "logs/microservice-.log";

    public string MinimumLogLevel { get; set; } = "Information";
}

public sealed class ResilienceOptions
{
    public bool EnableStandardResilience { get; set; } = true;

    [Range(1, 10)]
    public int MaxRetryAttempts { get; set; } = 3;

    [Range(50, 5000)]
    public int BaseDelayMs { get; set; } = 200;

    [Range(0.1, 1.0)]
    public double CircuitBreakerFailureRatio { get; set; } = 0.5;

    [Range(1, 120)]
    public int CircuitBreakerDurationSeconds { get; set; } = 30;

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 15;
}

public sealed class SecurityOptions
{
    public bool Enabled { get; set; } = false;

    public string? Authority { get; set; }

    public string? Audience { get; set; }

    public string? Issuer { get; set; }

    public bool RequireHttpsMetadata { get; set; } = false;

    public bool ValidateAudience { get; set; } = true;

    public bool ValidateIssuer { get; set; } = true;
}

public sealed class MessagingOptions
{
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Supported transports: "InMemory", "RabbitMQ". Defaults to "InMemory".
    /// </summary>
    public string Transport { get; set; } = "InMemory";

    public string Host { get; set; } = "localhost";

    public string VirtualHost { get; set; } = "/";

    public string Username { get; set; } = "guest";

    public string Password { get; set; } = "guest";

    public ushort Port { get; set; } = 5672;

    public bool EnableOutbox { get; set; } = false;
}

public sealed class ApiOptions
{
    public bool EnableOpenApi { get; set; } = true;

    public bool EnableScalar { get; set; } = true;

    public string ScalarEndpoint { get; set; } = "/scalar/v1";

    public bool EnableProblemDetails { get; set; } = true;

    public bool EnableVersioning { get; set; } = true;

    public string DefaultApiVersion { get; set; } = "1.0";
}
