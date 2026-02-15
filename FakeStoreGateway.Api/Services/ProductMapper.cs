using FakeStoreGateway.Api.Contracts;
using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Vendor;

namespace FakeStoreGateway.Api.Services;

public static class ProductMapper
{
    public static Product ToEntity(VendorProductDto dto, DateTime nowUtc)
    {
        return new Product
        {
            VendorProductId = dto.Id,
            Title = dto.Title,
            Price = dto.Price,
            Description = dto.Description,
            Category = dto.Category,
            Image = dto.Image,
            CreatedAtUtc = nowUtc,
            LastSyncedAtUtc = nowUtc
        };
    }

    public static ProductResponse ToResponse(Product product)
    {
        return new ProductResponse(
            product.VendorProductId,
            product.Title,
            product.Price,
            product.Description,
            product.Category,
            product.Image,
            product.LastSyncedAtUtc);
    }
}
