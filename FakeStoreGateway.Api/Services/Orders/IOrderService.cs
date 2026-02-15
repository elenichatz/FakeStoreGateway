using FakeStoreGateway.Api.Contracts.Orders;

namespace FakeStoreGateway.Api.Services.Orders;

public interface IOrderService
{
    Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken);
    Task<OrderResponse?> GetByIdAsync(int orderId, CancellationToken cancellationToken);
    Task<OrderResponse?> UpdateAsync(int orderId, UpdateOrderRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int orderId, DeleteOrderRequest request, CancellationToken cancellationToken);
    Task<OrderExecutionResponse?> ExecuteAsync(int orderId, int accountId, CancellationToken cancellationToken);
}
