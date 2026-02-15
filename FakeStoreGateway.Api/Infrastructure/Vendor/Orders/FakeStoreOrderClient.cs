using System.Text;
using System.Text.Json;
using FakeStoreGateway.Api.Infrastructure.Vendor;

namespace FakeStoreGateway.Api.Infrastructure.Vendor.Orders;

public class FakeStoreOrderClient(HttpClient httpClient, ILogger<FakeStoreOrderClient> logger) : IFakeStoreOrderClient
{
    public async Task<int> CreateOrderAsync(VendorOrderUpsertDto request, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Post, "/carts", request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        try
        {
            var payload = JsonSerializer.Deserialize<VendorOrderResponseDto>(body);
            if (payload is null || payload.Id <= 0)
            {
                throw new VendorIntegrationException("Vendor create order response was invalid.");
            }

            return payload.Id;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid create order payload returned by vendor.");
            throw new VendorIntegrationException("Vendor returned an invalid payload for order creation.", ex);
        }
    }

    public async Task UpdateOrderAsync(int vendorOrderId, VendorOrderUpsertDto request, CancellationToken cancellationToken)
    {
        using var _ = await SendAsync(HttpMethod.Put, $"/carts/{vendorOrderId}", request, cancellationToken);
    }

    public async Task DeleteOrderAsync(int vendorOrderId, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Delete, $"/carts/{vendorOrderId}");
        using var response = await SendRawAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new VendorIntegrationException(
                $"Vendor returned non-success status code {(int)response.StatusCode} ({response.StatusCode}) while deleting order.");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        VendorOrderUpsertDto request,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(request);

        using var message = new HttpRequestMessage(method, path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        var response = await SendRawAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new VendorIntegrationException(
                $"Vendor returned non-success status code {(int)response.StatusCode} ({response.StatusCode}).");
        }

        return response;
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpRequestMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.SendAsync(message, cancellationToken);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Timeout while calling Fake Store vendor order API.");
            throw new VendorIntegrationException("Vendor request timed out.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "HTTP request failure while calling Fake Store vendor order API.");
            throw new VendorIntegrationException("Could not reach vendor API.", ex);
        }
    }
}
