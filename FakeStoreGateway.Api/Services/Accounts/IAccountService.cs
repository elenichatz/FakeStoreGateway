using FakeStoreGateway.Api.Contracts.Accounts;

namespace FakeStoreGateway.Api.Services.Accounts;

public interface IAccountService
{
    Task<AccountResponse> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken);
    Task<AccountResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<AccountResponse?> UpdateAsync(int id, UpdateAccountRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
