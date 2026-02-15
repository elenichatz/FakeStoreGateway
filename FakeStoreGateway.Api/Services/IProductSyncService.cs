namespace FakeStoreGateway.Api.Services;

public interface IProductSyncService
{
    Task<int> SyncProductsAsync(CancellationToken cancellationToken);
}
