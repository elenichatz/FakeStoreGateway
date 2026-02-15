using FakeStoreGateway.Api.Contracts.Orders;
using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Persistence;
using FakeStoreGateway.Api.Infrastructure.Repositories;
using FakeStoreGateway.Api.Infrastructure.Repositories.Orders;
using FakeStoreGateway.Api.Infrastructure.Vendor.Orders;
using FakeStoreGateway.Api.Services.Orders;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Tests.Unit.Orders;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldBlock_WhenPendingOrderExistsForSameProduct_EvenWhenDraft()
    {
        await using var db = CreateContext();
        var service = CreateSut(db, out _);

        var account = await SeedAccountAsync(db);
        var product = await SeedProductAsync(db, 11, "electronics", 100m);

        db.Orders.Add(new Order
        {
            AccountId = account.Id,
            IdempotencyKey = "existing-key",
            RequestPayloadHash = "hash",
            Status = OrderStatus.Pending,
            SubtotalAmount = 100,
            DiscountAmount = 0,
            TotalAmount = 100,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            SubmittedAtUtc = DateTime.UtcNow,
            Items =
            [
                new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = 100, LineTotal = 100 }
            ]
        });
        await db.SaveChangesAsync();

        var request = new CreateOrderRequest
        {
            AccountId = account.Id,
            IdempotencyKey = "new-key",
            Submit = false,
            Items = [new CreateOrderItemRequest { ProductId = 11, Quantity = 1 }]
        };

        Func<Task> act = async () => await service.CreateAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<OrderBusinessRuleException>()
            .WithMessage("*pending order*");
    }

    [Fact]
    public async Task CreateAsync_ShouldApplyDiscount_WhenWomensQtyAtLeastFive()
    {
        await using var db = CreateContext();
        var service = CreateSut(db, out var vendorClient);

        var account = await SeedAccountAsync(db);
        await SeedProductAsync(db, 101, "women's clothing", 20m);
        await SeedProductAsync(db, 202, "jewelery", 50m);

        var request = new CreateOrderRequest
        {
            AccountId = account.Id,
            IdempotencyKey = "discount-key",
            Submit = false,
            Items =
            [
                new CreateOrderItemRequest { ProductId = 101, Quantity = 5 },
                new CreateOrderItemRequest { ProductId = 202, Quantity = 2 }
            ]
        };

        var result = await service.CreateAsync(request, CancellationToken.None);

        result.SubtotalAmount.Should().Be(200m);
        result.DiscountAmount.Should().Be(10m);
        result.TotalAmount.Should().Be(190m);
        vendorClient.CreateCalls.Should().Be(1);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldThrow_WhenOrderAlreadySubmitted()
    {
        await using var db = CreateContext();
        var service = CreateSut(db, out _);

        var account = await SeedAccountAsync(db);
        var product = await SeedProductAsync(db, 301, "electronics", 10m);

        var order = new Order
        {
            AccountId = account.Id,
            IdempotencyKey = "execute-key",
            RequestPayloadHash = "hash",
            Status = OrderStatus.Submitted,
            SubtotalAmount = 10,
            DiscountAmount = 0,
            TotalAmount = 10,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            SubmittedAtUtc = DateTime.UtcNow,
            Items = [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = 10, LineTotal = 10 }]
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        Func<Task> act = async () => await service.ExecuteAsync(order.Id, account.Id, CancellationToken.None);

        await act.Should().ThrowAsync<OrderBusinessRuleException>()
            .WithMessage("*already submitted*");
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrow_WhenOrderSubmitted()
    {
        await using var db = CreateContext();
        var service = CreateSut(db, out _);

        var account = await SeedAccountAsync(db);
        var product = await SeedProductAsync(db, 401, "electronics", 10m);

        var order = new Order
        {
            AccountId = account.Id,
            IdempotencyKey = "update-key",
            RequestPayloadHash = "hash",
            Status = OrderStatus.Submitted,
            SubtotalAmount = 10,
            DiscountAmount = 0,
            TotalAmount = 10,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            SubmittedAtUtc = DateTime.UtcNow,
            Items = [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = 10, LineTotal = 10 }]
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var request = new UpdateOrderRequest
        {
            AccountId = account.Id,
            Submit = false,
            Items = [new UpdateOrderItemRequest { ProductId = 401, Quantity = 2 }]
        };

        Func<Task> act = async () => await service.UpdateAsync(order.Id, request, CancellationToken.None);

        await act.Should().ThrowAsync<OrderBusinessRuleException>()
            .WithMessage("*only be updated when not submitted*");
    }

    [Fact]
    public async Task DeleteAsync_ShouldThrow_WhenOrderSubmitted()
    {
        await using var db = CreateContext();
        var service = CreateSut(db, out _);

        var account = await SeedAccountAsync(db);
        var product = await SeedProductAsync(db, 501, "electronics", 10m);

        var order = new Order
        {
            AccountId = account.Id,
            IdempotencyKey = "delete-key",
            RequestPayloadHash = "hash",
            Status = OrderStatus.Submitted,
            SubtotalAmount = 10,
            DiscountAmount = 0,
            TotalAmount = 10,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            SubmittedAtUtc = DateTime.UtcNow,
            Items = [new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = 10, LineTotal = 10 }]
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var request = new DeleteOrderRequest
        {
            AccountId = account.Id,
            IdempotencyKey = "delete-key"
        };

        Func<Task> act = async () => await service.DeleteAsync(order.Id, request, CancellationToken.None);

        await act.Should().ThrowAsync<OrderBusinessRuleException>()
            .WithMessage("*only be deleted when not submitted*");
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static OrderService CreateSut(ApplicationDbContext db, out FakeVendorOrderClient vendorClient)
    {
        var orderRepository = new OrderRepository(db);
        var accountRepository = new AccountRepository(db);
        var productRepository = new ProductRepository(db);
        vendorClient = new FakeVendorOrderClient();

        return new OrderService(orderRepository, accountRepository, productRepository, vendorClient);
    }

    private static async Task<Account> SeedAccountAsync(ApplicationDbContext db)
    {
        var account = new Account
        {
            VendorUserId = 10,
            Email = $"{Guid.NewGuid():N}@example.com",
            FirstName = "Jane",
            LastName = "Doe",
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        db.Accounts.Add(account);
        await db.SaveChangesAsync();
        db.Entry(account).State = EntityState.Detached;
        return account;
    }

    private static async Task<Product> SeedProductAsync(ApplicationDbContext db, int vendorProductId, string category, decimal price)
    {
        var product = new Product
        {
            VendorProductId = vendorProductId,
            Title = $"Product-{vendorProductId}",
            Price = price,
            Description = "desc",
            Category = category,
            Image = "img",
            CreatedAtUtc = DateTime.UtcNow,
            LastSyncedAtUtc = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync();
        db.Entry(product).State = EntityState.Detached;
        return product;
    }

    private sealed class FakeVendorOrderClient : IFakeStoreOrderClient
    {
        public int CreateCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public int DeleteCalls { get; private set; }

        public Task<int> CreateOrderAsync(VendorOrderUpsertDto request, CancellationToken cancellationToken)
        {
            CreateCalls++;
            return Task.FromResult(999);
        }

        public Task UpdateOrderAsync(int vendorOrderId, VendorOrderUpsertDto request, CancellationToken cancellationToken)
        {
            UpdateCalls++;
            return Task.CompletedTask;
        }

        public Task DeleteOrderAsync(int vendorOrderId, CancellationToken cancellationToken)
        {
            DeleteCalls++;
            return Task.CompletedTask;
        }
    }
}
