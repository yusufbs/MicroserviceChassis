namespace Sample.Orders.Contracts;

public record CreateOrderRequest(string CustomerId, decimal Amount, List<string> Items);

public record OrderResponse(Guid OrderId, string CustomerId, decimal Amount, string Status);
