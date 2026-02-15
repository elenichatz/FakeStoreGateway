using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Persistence;
using FakeStoreGateway.Api.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Tests.Unit;

public class ProductRepositoryTests
{
    [Fact]
    public async Task UpsertRangeAsync_ShouldInsertAndUpdate_ByVendorProductId()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        await using var context = new ApplicationDbContext(options);
        var repository = new ProductRepository(context);

        var firstSync = new Product
        {
            VendorProductId = 1,
            Title = "Basic",
            Price = 10,
            Description = "desc",
            Category = "cloud",
            Image = "img1",
            CreatedAtUtc = DateTime.UtcNow,
            LastSyncedAtUtc = DateTime.UtcNow
        };

        await repository.UpsertRangeAsync(new[] { firstSync }, CancellationToken.None);

        var secondSync = new Product
        {
            VendorProductId = 1,
            Title = "Basic Updated",
            Price = 12,
            Description = "desc2",
            Category = "cloud",
            Image = "img2",
            CreatedAtUtc = DateTime.UtcNow,
            LastSyncedAtUtc = DateTime.UtcNow
        };

        await repository.UpsertRangeAsync(new[] { secondSync }, CancellationToken.None);

        var products = await repository.GetAllAsync(CancellationToken.None);
        products.Should().HaveCount(1);
        products.Single().Title.Should().Be("Basic Updated");
        products.Single().Price.Should().Be(12);
    }
}
