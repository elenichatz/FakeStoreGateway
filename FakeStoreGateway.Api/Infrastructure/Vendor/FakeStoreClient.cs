using System.Net;
using System.Text.Json;

namespace FakeStoreGateway.Api.Infrastructure.Vendor;

public class FakeStoreClient(HttpClient httpClient, ILogger<FakeStoreClient> logger) : IFakeStoreClient
{
    public async Task<IReadOnlyCollection<VendorProductDto>> GetProductsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync("/products", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new VendorIntegrationException(
                    $"Vendor returned non-success status code {(int)response.StatusCode} ({response.StatusCode}).");
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var products = await JsonSerializer.DeserializeAsync<List<VendorProductDto>>(
                responseStream,
                cancellationToken: cancellationToken);

            if (products is null)
            {
                throw new VendorIntegrationException("Vendor payload was empty or malformed.");
            }

            return products;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Timeout while calling Fake Store vendor API.");
            throw new VendorIntegrationException("Vendor request timed out.", ex);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid payload from Fake Store vendor API.");
            throw new VendorIntegrationException("Vendor returned an invalid payload.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "HTTP request failure while calling Fake Store vendor API.");
            throw new VendorIntegrationException("Could not reach vendor API.", ex);
        }
    }
}
