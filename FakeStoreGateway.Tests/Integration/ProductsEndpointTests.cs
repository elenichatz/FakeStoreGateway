using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace FakeStoreGateway.Tests.Integration;

public class ProductsEndpointTests : IClassFixture<TestApplicationFactory>
{
    private readonly TestApplicationFactory _factory;

    public ProductsEndpointTests(TestApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetProducts_ShouldReturnPersistedProducts()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.Products.Add(new Product
        {
            VendorProductId = 7,
            Title = "Seed Product",
            Price = 9.99m,
            Description = "Seed Desc",
            Category = "cloud",
            Image = "seed-image",
            CreatedAtUtc = DateTime.UtcNow,
            LastSyncedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/products");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<List<ProductApiResponse>>();
        payload.Should().NotBeNull();
        payload!.Should().ContainSingle(x => x.Id == 7 && x.Title == "Seed Product");
    }

    private sealed class ProductApiResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }
}
