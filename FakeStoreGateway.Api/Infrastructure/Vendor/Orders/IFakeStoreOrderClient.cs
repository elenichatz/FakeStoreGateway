namespace FakeStoreGateway.Api.Infrastructure.Vendor.Orders;

public interface IFakeStoreOrderClient
{
    Task<int> CreateOrderAsync(VendorOrderUpsertDto request, CancellationToken cancellationToken);
    Task UpdateOrderAsync(int vendorOrderId, VendorOrderUpsertDto request, CancellationToken cancellationToken);
    Task DeleteOrderAsync(int vendorOrderId, CancellationToken cancellationToken);
}
