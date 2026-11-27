using Microservice.Platform.Hosting.Configuration;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Microservice.Platform.Hosting.Logging;

public static class SerilogLoggingExtensions
{
    public static LoggerConfiguration ConfigureMicroserviceLogging(
        this LoggerConfiguration config,
        MicroserviceOptions options)
    {
        var minLevel = Enum.TryParse<LogEventLevel>(options.Observability.MinimumLogLevel, true, out var parsedLevel)
            ? parsedLevel
            : LogEventLevel.Information;

        config
            .MinimumLevel.Is(minLevel)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("ServiceName", options.ServiceInfo.ServiceName)
            .Enrich.WithProperty("ServiceVersion", options.ServiceInfo.ServiceVersion)
            .Enrich.WithProperty("Environment", options.ServiceInfo.Environment)
            .Enrich.WithProperty("InstanceId", options.ServiceInfo.InstanceId);

        if (options.Observability.EnableConsoleSink)
        {
            config.WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{ServiceName}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}");
        }

        if (options.Observability.EnableFileSink)
        {
            config.WriteTo.File(
                formatter: new CompactJsonFormatter(),
                path: options.Observability.FileLogPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7);
        }

        return config;
    }
}
