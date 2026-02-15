using System.Text;
using System.Text.Json;

namespace FakeStoreGateway.Api.Infrastructure.Vendor.Users;

public class FakeStoreUserClient(HttpClient httpClient, ILogger<FakeStoreUserClient> logger) : IFakeStoreUserClient
{
    public async Task<int> CreateUserAsync(VendorUserUpsertDto request, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Post, "/users", request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        try
        {
            var payload = JsonSerializer.Deserialize<VendorUserResponseDto>(body);
            if (payload is null || payload.Id <= 0)
            {
                throw new VendorIntegrationException("Vendor create user response was invalid.");
            }

            return payload.Id;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid create user payload returned by vendor.");
            throw new VendorIntegrationException("Vendor returned an invalid payload for user creation.", ex);
        }
    }

    public async Task UpdateUserAsync(int vendorUserId, VendorUserUpsertDto request, CancellationToken cancellationToken)
    {
        using var _ = await SendAsync(HttpMethod.Put, $"/users/{vendorUserId}", request, cancellationToken);
    }

    public async Task DeleteUserAsync(int vendorUserId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/users/{vendorUserId}");
        using var response = await SendRawAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new VendorIntegrationException(
                $"Vendor returned non-success status code {(int)response.StatusCode} ({response.StatusCode}) while deleting user.");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        VendorUserUpsertDto request,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(request);
        using var message = new HttpRequestMessage(method, path)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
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
            logger.LogWarning(ex, "Timeout while calling Fake Store vendor user API.");
            throw new VendorIntegrationException("Vendor request timed out.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "HTTP request failure while calling Fake Store vendor user API.");
            throw new VendorIntegrationException("Could not reach vendor API.", ex);
        }
    }
}
