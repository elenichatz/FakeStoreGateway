namespace FakeStoreGateway.Api.Infrastructure.Vendor;

public class VendorIntegrationException : Exception
{
    public VendorIntegrationException(string message)
        : base(message)
    {
    }

    public VendorIntegrationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
