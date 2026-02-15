using FakeStoreGateway.Api.Contracts.Accounts;
using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Repositories;
using FakeStoreGateway.Api.Infrastructure.Vendor.Users;

namespace FakeStoreGateway.Api.Services.Accounts;

public class AccountService(IAccountRepository accountRepository, IFakeStoreUserClient vendorClient) : IAccountService
{
    public async Task<AccountResponse> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        ValidateRequiredFields(request.Email, request.FirstName, request.LastName);

        var existing = await accountRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (existing is not null)
        {
            throw new BusinessRuleException("An account with this email already exists.");
        }

        var vendorRequest = AccountMapper.ToVendorRequest(request.Email, request.FirstName, request.LastName);
        var vendorUserId = await vendorClient.CreateUserAsync(vendorRequest, cancellationToken);

        var now = DateTime.UtcNow;
        var account = new Account
        {
            VendorUserId = vendorUserId,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        await accountRepository.AddAsync(account, cancellationToken);
        return AccountMapper.ToResponse(account);
    }

    public async Task<AccountResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(id, cancellationToken);
        return account is null ? null : AccountMapper.ToResponse(account);
    }

    public async Task<AccountResponse?> UpdateAsync(int id, UpdateAccountRequest request, CancellationToken cancellationToken)
    {
        ValidateRequiredFields(request.Email, request.FirstName, request.LastName);

        var account = await accountRepository.GetByIdAsync(id, cancellationToken);
        if (account is null)
        {
            return null;
        }

        if (!string.Equals(account.Email, request.Email, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException("Email cannot be updated.");
        }

        var vendorRequest = AccountMapper.ToVendorRequest(account.Email, request.FirstName, request.LastName);
        await vendorClient.UpdateUserAsync(account.VendorUserId, vendorRequest, cancellationToken);

        account.FirstName = request.FirstName;
        account.LastName = request.LastName;
        account.UpdatedAtUtc = DateTime.UtcNow;

        await accountRepository.UpdateAsync(account, cancellationToken);
        return AccountMapper.ToResponse(account);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(id, cancellationToken);
        if (account is null)
        {
            return false;
        }

        await vendorClient.DeleteUserAsync(account.VendorUserId, cancellationToken);
        await accountRepository.DeleteAsync(account, cancellationToken);

        return true;
    }

    private static void ValidateRequiredFields(string email, string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new BusinessRuleException("Email is required.");
        }

        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new BusinessRuleException("First name is required.");
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new BusinessRuleException("Last name is required.");
        }
    }
}
