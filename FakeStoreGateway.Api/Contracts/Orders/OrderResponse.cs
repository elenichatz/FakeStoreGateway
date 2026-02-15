namespace FakeStoreGateway.Api.Contracts.Orders;

public record OrderResponse(
    int Id,
    int AccountId,
    string Status,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? SubmittedAtUtc,
    IReadOnlyCollection<OrderItemResponse> Items);

public record OrderItemResponse(
    int ProductId,
    string ProductTitle,
    string Category,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);
