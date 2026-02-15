namespace FakeStoreGateway.Api.Contracts.Orders;

public record OrderExecutionResponse(
    int OrderId,
    string Status,
    DateTime SubmittedAtUtc);
