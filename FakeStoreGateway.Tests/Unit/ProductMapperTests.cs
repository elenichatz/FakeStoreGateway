using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Vendor;
using FakeStoreGateway.Api.Services;
using FluentAssertions;

namespace FakeStoreGateway.Tests.Unit;

public class ProductMapperTests
{
    [Fact]
    public void ToEntity_ShouldMapVendorFields_AndExcludeRatingFromDomain()
    {
        var now = DateTime.UtcNow;
        var dto = new VendorProductDto
        {
            Id = 20,
            Title = "Cloud plan",
            Price = 25.99m,
            Description = "Monthly subscription",
            Category = "cloud",
            Image = "image-url",
            Rating = new VendorRatingDto { Rate = 4.8m, Count = 100 }
        };

        var result = ProductMapper.ToEntity(dto, now);

        result.VendorProductId.Should().Be(dto.Id);
        result.Title.Should().Be(dto.Title);
        result.Price.Should().Be(dto.Price);
        result.Description.Should().Be(dto.Description);
        result.Category.Should().Be(dto.Category);
        result.Image.Should().Be(dto.Image);

        typeof(Product).GetProperties().Select(x => x.Name)
            .Should().NotContain(new[] { "Rating", "Rate", "Count" });
    }
}
