namespace FakeStoreGateway.Api.Contracts.Accounts;

public record AccountResponse(
    int Id,
    int VendorUserId,
    string Email,
    string FirstName,
    string LastName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
