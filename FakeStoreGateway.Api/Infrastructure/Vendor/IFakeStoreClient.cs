namespace FakeStoreGateway.Api.Infrastructure.Vendor;

public interface IFakeStoreClient
{
    Task<IReadOnlyCollection<VendorProductDto>> GetProductsAsync(CancellationToken cancellationToken);
}
