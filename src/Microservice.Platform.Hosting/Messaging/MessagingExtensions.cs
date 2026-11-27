using MassTransit;
using Microservice.Platform.Hosting.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Microservice.Platform.Hosting.Messaging;

public static class MessagingExtensions
{
    public static IServiceCollection AddMicroserviceMessaging(
        this IServiceCollection services,
        MicroserviceOptions options,
        Action<IBusRegistrationConfigurator>? configureBus = null)
    {
        if (!options.Messaging.Enabled)
        {
            return services;
        }

        services.AddMassTransit(busConfig =>
        {
            busConfig.SetKebabCaseEndpointNameFormatter();

            // Allow caller to register consumers, sagas, activities
            configureBus?.Invoke(busConfig);

            if (options.Messaging.Transport.Equals("RabbitMQ", StringComparison.OrdinalIgnoreCase))
            {
                busConfig.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(options.Messaging.Host, options.Messaging.Port, options.Messaging.VirtualHost, h =>
                    {
                        h.Username(options.Messaging.Username);
                        h.Password(options.Messaging.Password);
                    });

                    cfg.ConfigureEndpoints(context);
                });
            }
            else
            {
                // Default to InMemory (ideal for local development, integration tests, or decoupled intra-process events)
                busConfig.UsingInMemory((context, cfg) =>
                {
                    cfg.ConfigureEndpoints(context);
                });
            }
        });

        return services;
    }
}
