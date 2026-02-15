using FakeStoreGateway.Api.Contracts;
using FakeStoreGateway.Api.Infrastructure.Repositories;

namespace FakeStoreGateway.Api.Services;

public class ProductQueryService(IProductRepository repository) : IProductQueryService
{
    public async Task<IReadOnlyCollection<ProductResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var products = await repository.GetAllAsync(cancellationToken);
        return products.Select(ProductMapper.ToResponse).ToList();
    }

    public async Task<ProductResponse?> GetByIdAsync(int vendorProductId, CancellationToken cancellationToken)
    {
        var product = await repository.GetByVendorProductIdAsync(vendorProductId, cancellationToken);
        return product is null ? null : ProductMapper.ToResponse(product);
    }
}
