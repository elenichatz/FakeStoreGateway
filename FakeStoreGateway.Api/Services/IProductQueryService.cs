using FakeStoreGateway.Api.Contracts;

namespace FakeStoreGateway.Api.Services;

public interface IProductQueryService
{
    Task<IReadOnlyCollection<ProductResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<ProductResponse?> GetByIdAsync(int vendorProductId, CancellationToken cancellationToken);
}
