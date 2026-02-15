namespace FakeStoreGateway.Api.Security;

public class ApiKeyAuthOptions
{
    public bool Enabled { get; set; }
    public string HeaderName { get; set; } = "X-API-Key";
    public string ApiKey { get; set; } = string.Empty;
}
