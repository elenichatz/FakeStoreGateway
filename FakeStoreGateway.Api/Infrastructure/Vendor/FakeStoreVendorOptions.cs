namespace FakeStoreGateway.Api.Infrastructure.Vendor;

public class FakeStoreVendorOptions
{
    public string BaseUrl { get; set; } = "https://fakestoreapi.com";
    public int TimeoutSeconds { get; set; } = 10;
}
