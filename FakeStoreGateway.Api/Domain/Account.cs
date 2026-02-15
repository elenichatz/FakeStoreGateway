namespace FakeStoreGateway.Api.Domain;

public class Account
{
    public int Id { get; set; }
    public int VendorUserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public List<Order> Orders { get; set; } = new();
}
