using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Api.Infrastructure.Repositories;

public class ProductRepository(ApplicationDbContext dbContext) : IProductRepository
{
    public async Task<IReadOnlyCollection<Product>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Products
            .AsNoTracking()
            .OrderBy(x => x.VendorProductId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByVendorProductIdAsync(int vendorProductId, CancellationToken cancellationToken)
    {
        return await dbContext.Products
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.VendorProductId == vendorProductId, cancellationToken);
    }

    public async Task UpsertRangeAsync(IReadOnlyCollection<Product> products, CancellationToken cancellationToken)
    {
        if (products.Count == 0)
        {
            return;
        }

        var vendorIds = products.Select(p => p.VendorProductId).ToList();

        var existing = await dbContext.Products
            .Where(x => vendorIds.Contains(x.VendorProductId))
            .ToDictionaryAsync(x => x.VendorProductId, cancellationToken);

        foreach (var product in products)
        {
            if (existing.TryGetValue(product.VendorProductId, out var current))
            {
                current.Title = product.Title;
                current.Price = product.Price;
                current.Description = product.Description;
                current.Category = product.Category;
                current.Image = product.Image;
                current.LastSyncedAtUtc = product.LastSyncedAtUtc;
            }
            else
            {
                dbContext.Products.Add(product);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
