namespace FakeStoreGateway.Api.Contracts;

public record ProductResponse(
    int Id,
    string Title,
    decimal Price,
    string Description,
    string Category,
    string Image,
    DateTime LastSyncedAtUtc);
