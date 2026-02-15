using System.Security.Cryptography;
using FakeStoreGateway.Api.Contracts.Accounts;
using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Vendor.Users;

namespace FakeStoreGateway.Api.Services.Accounts;

public static class AccountMapper
{
    public static VendorUserUpsertDto ToVendorRequest(string email, string firstName, string lastName)
    {
        return new VendorUserUpsertDto
        {
            Email = email,
            Username = BuildUsername(email),
            Password = BuildStrongPassword(),
            Name = new VendorNameDto
            {
                FirstName = firstName,
                LastName = lastName
            }
        };
    }

    public static AccountResponse ToResponse(Account account)
    {
        return new AccountResponse(
            account.Id,
            account.VendorUserId,
            account.Email,
            account.FirstName,
            account.LastName,
            account.CreatedAtUtc,
            account.UpdatedAtUtc);
    }

    private static string BuildUsername(string email)
    {
        var prefix = email.Split('@', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return $"user-{Guid.NewGuid():N}";
        }

        return prefix.Length <= 20 ? prefix : prefix[..20];
    }

    private static string BuildStrongPassword()
    {
        var bytes = RandomNumberGenerator.GetBytes(18);
        var token = Convert.ToBase64String(bytes)
            .Replace("+", "A")
            .Replace("/", "b")
            .Replace("=", "9");

        return $"Vndr#{token}";
    }
}
