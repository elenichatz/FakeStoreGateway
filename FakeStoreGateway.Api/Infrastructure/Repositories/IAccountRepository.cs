using FakeStoreGateway.Api.Domain;

namespace FakeStoreGateway.Api.Infrastructure.Repositories;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    Task AddAsync(Account account, CancellationToken cancellationToken);
    Task UpdateAsync(Account account, CancellationToken cancellationToken);
    Task DeleteAsync(Account account, CancellationToken cancellationToken);
}
