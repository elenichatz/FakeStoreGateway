using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Json;

namespace FakeStoreGateway.Tests.Integration;

public class AsyncAndAuthTests : IClassFixture<TestApplicationFactory>
{
    private readonly TestApplicationFactory _factory;

    public AsyncAndAuthTests(TestApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProductsSync_ShouldReturnOperation_AndEventuallyComplete()
    {
        var client = _factory.CreateClient();

        var submit = await client.PostAsync("/api/products/sync", null);
        submit.StatusCode.Should().Be(HttpStatusCode.Accepted);

        var operation = await submit.Content.ReadFromJsonAsync<OperationEnvelope>();
        operation.Should().NotBeNull();
        operation!.OperationId.Should().NotBe(Guid.Empty);

        OperationStatus? status = null;
        for (var i = 0; i < 30; i++)
        {
            await Task.Delay(200);
            var statusResponse = await client.GetAsync($"/api/operations/{operation.OperationId}");
            statusResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            status = await statusResponse.Content.ReadFromJsonAsync<OperationStatus>();

            if (status is not null && status.Status is "Succeeded" or "Failed" or "DeadLetter")
            {
                break;
            }
        }

        status.Should().NotBeNull();
        status!.Status.Should().BeOneOf("Succeeded", "Failed", "DeadLetter");
    }

    [Fact]
    public async Task ApiKeyEnabled_ShouldRejectWithoutKey_AndAllowWithKey()
    {
        using var securedFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ApiKeyAuth:Enabled"] = "true",
                    ["ApiKeyAuth:ApiKey"] = "integration-test-key",
                    ["ApiKeyAuth:HeaderName"] = "X-API-Key"
                });
            });
        });

        var noKeyClient = securedFactory.CreateClient();
        var unauthorized = await noKeyClient.GetAsync("/api/products");
        unauthorized.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var keyClient = securedFactory.CreateClient();
        keyClient.DefaultRequestHeaders.Add("X-API-Key", "integration-test-key");
        var authorized = await keyClient.GetAsync("/api/products");
        authorized.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private sealed class OperationEnvelope
    {
        public Guid OperationId { get; set; }
    }

    private sealed class OperationStatus
    {
        public string Status { get; set; } = string.Empty;
    }
}
