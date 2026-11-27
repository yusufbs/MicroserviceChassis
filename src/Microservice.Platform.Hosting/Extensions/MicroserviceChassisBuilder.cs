using MassTransit;
using Microservice.Platform.Hosting.Configuration;
using Microservice.Platform.Hosting.Messaging;
using Microservice.Platform.Hosting.Resilience;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Microservice.Platform.Hosting.Extensions;

public sealed class MicroserviceChassisBuilder
{
    public IServiceCollection Services { get; }
    public IConfiguration Configuration { get; }
    public MicroserviceOptions Options { get; }

    public MicroserviceChassisBuilder(
        IServiceCollection services,
        IConfiguration configuration,
        MicroserviceOptions options)
    {
        Services = services;
        Configuration = configuration;
        Options = options;
    }

    /// <summary>
    /// Configures event-driven messaging with MassTransit consumers and producers.
    /// </summary>
    public MicroserviceChassisBuilder AddMessaging(Action<IBusRegistrationConfigurator>? configureBus = null)
    {
        Services.AddMicroserviceMessaging(Options, configureBus);
        return this;
    }

    /// <summary>
    /// Registers a resilient HTTP client with Polly retry, circuit breaker, timeout, and correlation ID propagation.
    /// </summary>
    public MicroserviceChassisBuilder AddResilientClient<TClient, TImplementation>(Action<HttpClient>? configure = null)
        where TClient : class
        where TImplementation : class, TClient
    {
        Services.AddResilientHttpClient<TClient, TImplementation>(Options, configure);
        return this;
    }

    /// <summary>
    /// Allows programmatically overriding configuration options.
    /// </summary>
    public MicroserviceChassisBuilder Configure(Action<MicroserviceOptions> configure)
    {
        configure(Options);
        return this;
    }
}
