using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Api.Infrastructure.Repositories;

public class AccountRepository(ApplicationDbContext dbContext) : IAccountRepository
{
    public async Task<Account?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await dbContext.Accounts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await dbContext.Accounts.SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
    }

    public async Task AddAsync(Account account, CancellationToken cancellationToken)
    {
        dbContext.Accounts.Add(account);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Account account, CancellationToken cancellationToken)
    {
        dbContext.Accounts.Update(account);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Account account, CancellationToken cancellationToken)
    {
        dbContext.Accounts.Remove(account);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
