using MassTransit;
using Microservice.Platform.Hosting.Exceptions;
using Microservice.Platform.Hosting.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Bootstrap the complete microservice chassis (Observability, Resiliency, Docs, Health, Messaging)
var chassis = builder.AddMicroserviceChassis(c =>
{
    // Register MassTransit messaging
    c.AddMessaging();

    // Register resilient downstream HTTP client
    c.AddResilientClient<IPaymentGatewayClient, PaymentGatewayClient>(client =>
    {
        client.BaseAddress = new Uri("https://api.payment-gateway.internal");
    });
});

var app = builder.Build();

// Activate the chassis middleware pipeline
app.UseMicroserviceChassis();

// API Endpoints
var ordersGroup = app.MapGroup("/api/v1/orders").WithTags("Orders");

ordersGroup.MapPost("/", async (
    CreateOrderRequest request,
    IPublishEndpoint publishEndpoint,
    IPaymentGatewayClient paymentClient) =>
{
    if (string.IsNullOrWhiteSpace(request.CustomerId))
    {
        throw new ValidationException("Customer ID is required.", new Dictionary<string, string[]>
        {
            ["CustomerId"] = ["CustomerId cannot be null or empty."]
        });
    }

    if (request.Amount <= 0)
    {
        throw new ValidationException("Amount must be greater than zero.", new Dictionary<string, string[]>
        {
            ["Amount"] = ["Order amount must be positive."]
        });
    }

    var orderId = Guid.NewGuid();

    // Publish event via MassTransit
    await publishEndpoint.Publish(new OrderSubmittedEvent(orderId, request.CustomerId, request.Amount, DateTime.UtcNow));

    return Results.Created($"/api/v1/orders/{orderId}", new OrderResponse(orderId, request.CustomerId, request.Amount, "Accepted"));
})
.WithName("CreateOrder")
.Produces<OrderResponse>(StatusCodes.Status201Created)
.ProducesProblem(StatusCodes.Status400BadRequest);

ordersGroup.MapGet("/{id:guid}", (Guid id) =>
{
    if (id == Guid.Empty)
    {
        throw new NotFoundException($"Order with ID {id} was not found.");
    }

    return Results.Ok(new OrderResponse(id, "cust-101", 149.99m, "Processed"));
})
.WithName("GetOrderById")
.Produces<OrderResponse>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status404NotFound);

app.Run();

// Domain contracts
public record CreateOrderRequest(string CustomerId, decimal Amount, List<string> Items);
public record OrderResponse(Guid OrderId, string CustomerId, decimal Amount, string Status);
public record OrderSubmittedEvent(Guid OrderId, string CustomerId, decimal Amount, DateTime CreatedAtUtc);

// Sample resilient client interface and dummy implementation
public interface IPaymentGatewayClient
{
    Task<bool> AuthorizePaymentAsync(Guid orderId, decimal amount);
}

public class PaymentGatewayClient : IPaymentGatewayClient
{
    private readonly HttpClient _httpClient;

    public PaymentGatewayClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<bool> AuthorizePaymentAsync(Guid orderId, decimal amount)
    {
        return Task.FromResult(true);
    }
}
