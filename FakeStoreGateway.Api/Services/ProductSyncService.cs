using FakeStoreGateway.Api.Infrastructure.Repositories;
using FakeStoreGateway.Api.Infrastructure.Vendor;

namespace FakeStoreGateway.Api.Services;

public class ProductSyncService(IFakeStoreClient fakeStoreClient, IProductRepository repository) : IProductSyncService
{
    public async Task<int> SyncProductsAsync(CancellationToken cancellationToken)
    {
        var vendorProducts = await fakeStoreClient.GetProductsAsync(cancellationToken);
        var nowUtc = DateTime.UtcNow;
        var entities = vendorProducts.Select(x => ProductMapper.ToEntity(x, nowUtc)).ToList();

        await repository.UpsertRangeAsync(entities, cancellationToken);

        return entities.Count;
    }
}
