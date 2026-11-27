using MassTransit;
using Microservice.Platform.Hosting.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// Bootstrap headless worker microservice chassis
builder.AddMicroserviceWorkerChassis(chassis =>
{
    chassis.AddMessaging(bus =>
    {
        bus.AddConsumer<OrderSubmittedConsumer>();
    });
});

var host = builder.Build();
host.Run();

// Domain message contract
public record OrderSubmittedEvent(Guid OrderId, string CustomerId, decimal Amount, DateTime CreatedAtUtc);

// MassTransit consumer
public class OrderSubmittedConsumer : IConsumer<OrderSubmittedEvent>
{
    private readonly ILogger<OrderSubmittedConsumer> _logger;

    public OrderSubmittedConsumer(ILogger<OrderSubmittedConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<OrderSubmittedEvent> context)
    {
        _logger.LogInformation(
            "Notification Worker: Received OrderSubmittedEvent for OrderId: {OrderId}, CustomerId: {CustomerId}, Amount: {Amount:C}",
            context.Message.OrderId,
            context.Message.CustomerId,
            context.Message.Amount);

        return Task.CompletedTask;
    }
}
