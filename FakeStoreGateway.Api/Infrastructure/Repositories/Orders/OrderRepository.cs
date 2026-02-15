using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Api.Infrastructure.Repositories.Orders;

public class OrderRepository(ApplicationDbContext dbContext) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(int orderId, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .SingleOrDefaultAsync(x => x.Id == orderId, cancellationToken);
    }

    public async Task<Order?> GetByAccountAndIdempotencyKeyAsync(int accountId, string idempotencyKey, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .SingleOrDefaultAsync(
                x => x.AccountId == accountId && x.IdempotencyKey == idempotencyKey,
                cancellationToken);
    }

    public async Task<bool> HasPendingOrderForAnyProductAsync(
        int accountId,
        IReadOnlyCollection<int> productIds,
        int? excludeOrderId,
        CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
        {
            return false;
        }

        return await dbContext.Orders
            .Where(x => x.AccountId == accountId && x.Status == OrderStatus.Pending)
            .Where(x => !excludeOrderId.HasValue || x.Id != excludeOrderId.Value)
            .SelectMany(x => x.Items)
            .AnyAsync(i => productIds.Contains(i.ProductId), cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        foreach (var item in order.Items)
        {
            if (item.Product is not null)
            {
                dbContext.Attach(item.Product);
            }
        }

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken)
    {
        foreach (var item in order.Items)
        {
            if (item.Product is not null)
            {
                dbContext.Attach(item.Product);
            }
        }

        dbContext.Orders.Update(order);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Order order, CancellationToken cancellationToken)
    {
        dbContext.Orders.Remove(order);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
