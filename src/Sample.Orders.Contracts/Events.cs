namespace Sample.Orders.Contracts;

/// <summary>
/// Event emitted when a customer submits a new order.
/// </summary>
public record OrderSubmittedEvent(Guid OrderId, string CustomerId, decimal Amount, DateTime CreatedAtUtc);

/// <summary>
/// Event emitted by the order processor after fraud checks and inventory reservation complete.
/// </summary>
public record OrderProcessedEvent(Guid OrderId, string TrackingNumber, decimal TotalCharged, DateTime ProcessedAtUtc);
