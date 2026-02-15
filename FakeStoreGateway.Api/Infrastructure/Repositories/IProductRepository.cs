using FakeStoreGateway.Api.Domain;

namespace FakeStoreGateway.Api.Infrastructure.Repositories;

public interface IProductRepository
{
    Task<IReadOnlyCollection<Product>> GetAllAsync(CancellationToken cancellationToken);
    Task<Product?> GetByVendorProductIdAsync(int vendorProductId, CancellationToken cancellationToken);
    Task UpsertRangeAsync(IReadOnlyCollection<Product> products, CancellationToken cancellationToken);
}
