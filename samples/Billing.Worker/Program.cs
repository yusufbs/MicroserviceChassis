using MassTransit;
using Microservice.Platform.Hosting.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sample.Orders.Contracts;

var builder = Host.CreateApplicationBuilder(args);

// Bootstrap headless chassis and register consumer
builder.AddMicroserviceWorkerChassis(chassis =>
{
    chassis.AddMessaging(bus =>
    {
        bus.AddConsumer<OrderProcessedBillingConsumer>();
    });
});

var host = builder.Build();
host.Run();

// Consumer implementation
public class OrderProcessedBillingConsumer : IConsumer<OrderProcessedEvent>
{
    private readonly ILogger<OrderProcessedBillingConsumer> _logger;

    public OrderProcessedBillingConsumer(ILogger<OrderProcessedBillingConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<OrderProcessedEvent> context)
    {
        var message = context.Message;
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        _logger.LogInformation(
            "Billing Worker: [INVOICED] Generated Invoice #{InvoiceNumber} for OrderId: {OrderId}, Total Charged: {Amount:C} (Tracking: {Tracking})",
            invoiceNumber,
            message.OrderId,
            message.TotalCharged,
            message.TrackingNumber);

        return Task.CompletedTask;
    }
}
