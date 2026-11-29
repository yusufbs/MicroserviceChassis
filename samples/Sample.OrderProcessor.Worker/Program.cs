using MassTransit;
using Microservice.Platform.Hosting.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sample.Orders.Contracts;

var builder = Host.CreateApplicationBuilder(args);

// Bootstrap headless order processor worker microservice chassis
builder.AddMicroserviceWorkerChassis(chassis =>
{
    chassis.AddMessaging(bus =>
    {
        bus.AddConsumer<OrderProcessingConsumer>();
    });
});

var host = builder.Build();
host.Run();

// MassTransit consumer that reads the message and simulates multi-step business processing
public class OrderProcessingConsumer : IConsumer<OrderSubmittedEvent>
{
    private readonly ILogger<OrderProcessingConsumer> _logger;

    public OrderProcessingConsumer(ILogger<OrderProcessingConsumer> logger)
    {
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderSubmittedEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Order Processor: [START] Processing OrderId: {OrderId} for CustomerId: {CustomerId}, Amount: {Amount:C}",
            message.OrderId,
            message.CustomerId,
            message.Amount);

        // Simulated Step 1: Credit check & fraud screening
        _logger.LogInformation("Order Processor: [STEP 1/3] Verifying payment authorization and fraud scoring...");
        await Task.Delay(250, context.CancellationToken);

        // Simulated Step 2: Warehouse inventory reservation
        var trackingNumber = $"TRK-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}";
        _logger.LogInformation(
            "Order Processor: [STEP 2/3] Reserving inventory for OrderId: {OrderId}. Assigned TrackingNumber: {TrackingNumber}",
            message.OrderId,
            trackingNumber);
        await Task.Delay(200, context.CancellationToken);

        // Simulated Step 3: Publish downstream completed event
        var processedEvent = new OrderProcessedEvent(
            message.OrderId,
            trackingNumber,
            message.Amount,
            DateTime.UtcNow);

        await context.Publish(processedEvent, context.CancellationToken);

        _logger.LogInformation(
            "Order Processor: [COMPLETE] OrderId: {OrderId} successfully processed! Tracking: {TrackingNumber}",
            message.OrderId,
            trackingNumber);
    }
}
