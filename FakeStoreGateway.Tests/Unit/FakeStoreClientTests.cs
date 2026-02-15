using FakeStoreGateway.Api.Infrastructure.Vendor;
using FakeStoreGateway.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;

namespace FakeStoreGateway.Tests.Unit;

public class FakeStoreClientTests
{
    [Fact]
    public async Task GetProductsAsync_ShouldReturnProducts_WhenPayloadIsValid()
    {
        var payload = """
                      [
                        {
                          "id": 1,
                          "title": "Product",
                          "price": 10.5,
                          "description": "Desc",
                          "category": "electronics",
                          "image": "img",
                          "rating": { "rate": 4.5, "count": 20 }
                        }
                      ]
                      """;

        var httpClient = TestHttpMessageHandler.CreateClient(HttpStatusCode.OK, payload);
        var sut = new FakeStoreClient(httpClient, NullLogger<FakeStoreClient>.Instance);

        var result = await sut.GetProductsAsync(CancellationToken.None);

        result.Should().HaveCount(1);
        result.Single().Id.Should().Be(1);
    }

    [Fact]
    public async Task GetProductsAsync_ShouldThrowVendorIntegrationException_WhenStatusIsNonSuccess()
    {
        var httpClient = TestHttpMessageHandler.CreateClient(HttpStatusCode.BadGateway, "{}");
        var sut = new FakeStoreClient(httpClient, NullLogger<FakeStoreClient>.Instance);

        Func<Task> act = async () => await sut.GetProductsAsync(CancellationToken.None);

        await act.Should().ThrowAsync<VendorIntegrationException>()
            .WithMessage("*non-success*");
    }

    [Fact]
    public async Task GetProductsAsync_ShouldThrowVendorIntegrationException_WhenPayloadIsInvalid()
    {
        var httpClient = TestHttpMessageHandler.CreateClient(HttpStatusCode.OK, "not-json");
        var sut = new FakeStoreClient(httpClient, NullLogger<FakeStoreClient>.Instance);

        Func<Task> act = async () => await sut.GetProductsAsync(CancellationToken.None);

        await act.Should().ThrowAsync<VendorIntegrationException>()
            .WithMessage("*invalid payload*");
    }

    [Fact]
    public async Task GetProductsAsync_ShouldThrowVendorIntegrationException_WhenTimeoutOccurs()
    {
        var timeoutHandler = new TestHttpMessageHandler(async (_, _) =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(200));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]") };
        });

        var httpClient = new HttpClient(timeoutHandler)
        {
            BaseAddress = new Uri("https://fakestoreapi.com"),
            Timeout = TimeSpan.FromMilliseconds(50)
        };

        var sut = new FakeStoreClient(httpClient, NullLogger<FakeStoreClient>.Instance);

        Func<Task> act = async () => await sut.GetProductsAsync(CancellationToken.None);

        await act.Should().ThrowAsync<VendorIntegrationException>()
            .WithMessage("*timed out*");
    }
}
