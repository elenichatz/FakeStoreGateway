using FakeStoreGateway.Api.Domain;

namespace FakeStoreGateway.Api.Infrastructure.Repositories.Orders;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int orderId, CancellationToken cancellationToken);
    Task<Order?> GetByAccountAndIdempotencyKeyAsync(int accountId, string idempotencyKey, CancellationToken cancellationToken);
    Task<bool> HasPendingOrderForAnyProductAsync(
        int accountId,
        IReadOnlyCollection<int> productIds,
        int? excludeOrderId,
        CancellationToken cancellationToken);
    Task AddAsync(Order order, CancellationToken cancellationToken);
    Task UpdateAsync(Order order, CancellationToken cancellationToken);
    Task DeleteAsync(Order order, CancellationToken cancellationToken);
}
