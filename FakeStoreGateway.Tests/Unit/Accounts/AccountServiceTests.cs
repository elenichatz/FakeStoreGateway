using FakeStoreGateway.Api.Contracts.Accounts;
using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Persistence;
using FakeStoreGateway.Api.Infrastructure.Repositories;
using FakeStoreGateway.Api.Infrastructure.Vendor;
using FakeStoreGateway.Api.Infrastructure.Vendor.Users;
using FakeStoreGateway.Api.Services.Accounts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Tests.Unit.Accounts;

public class AccountServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreateVendorUserAndPersistLocalAccount()
    {
        await using var context = CreateContext();
        var repository = new AccountRepository(context);
        var vendorClient = new FakeVendorUserClient { NextCreatedUserId = 101 };
        var sut = new AccountService(repository, vendorClient);

        var result = await sut.CreateAsync(new CreateAccountRequest
        {
            Email = "john@example.com",
            FirstName = "John",
            LastName = "Doe"
        }, CancellationToken.None);

        result.Id.Should().BeGreaterThan(0);
        result.VendorUserId.Should().Be(101);
        result.Email.Should().Be("john@example.com");

        var stored = await repository.GetByIdAsync(result.Id, CancellationToken.None);
        stored.Should().NotBeNull();
        vendorClient.CreateCallCount.Should().Be(1);
    }

    [Fact]
    public async Task CreateAsync_ShouldNotPersist_WhenVendorFails()
    {
        await using var context = CreateContext();
        var repository = new AccountRepository(context);
        var vendorClient = new FakeVendorUserClient { ThrowOnCreate = true };
        var sut = new AccountService(repository, vendorClient);

        Func<Task> act = async () => await sut.CreateAsync(new CreateAccountRequest
        {
            Email = "john@example.com",
            FirstName = "John",
            LastName = "Doe"
        }, CancellationToken.None);

        await act.Should().ThrowAsync<VendorIntegrationException>();
        context.Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrow_WhenEmailChangeIsAttempted()
    {
        await using var context = CreateContext();
        var repository = new AccountRepository(context);
        var vendorClient = new FakeVendorUserClient();
        var sut = new AccountService(repository, vendorClient);

        var account = new Account
        {
            VendorUserId = 10,
            Email = "john@example.com",
            FirstName = "John",
            LastName = "Doe",
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        await repository.AddAsync(account, CancellationToken.None);

        Func<Task> act = async () => await sut.UpdateAsync(account.Id, new UpdateAccountRequest
        {
            Email = "new@example.com",
            FirstName = "John",
            LastName = "Updated"
        }, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*Email cannot be updated*");
        vendorClient.UpdateCallCount.Should().Be(0);
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteVendorAndLocalAccount()
    {
        await using var context = CreateContext();
        var repository = new AccountRepository(context);
        var vendorClient = new FakeVendorUserClient();
        var sut = new AccountService(repository, vendorClient);

        var account = new Account
        {
            VendorUserId = 10,
            Email = "john@example.com",
            FirstName = "John",
            LastName = "Doe",
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        await repository.AddAsync(account, CancellationToken.None);

        var deleted = await sut.DeleteAsync(account.Id, CancellationToken.None);

        deleted.Should().BeTrue();
        vendorClient.DeleteCallCount.Should().Be(1);
        (await repository.GetByIdAsync(account.Id, CancellationToken.None)).Should().BeNull();
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private sealed class FakeVendorUserClient : IFakeStoreUserClient
    {
        public int NextCreatedUserId { get; set; } = 1;
        public bool ThrowOnCreate { get; set; }
        public int CreateCallCount { get; private set; }
        public int UpdateCallCount { get; private set; }
        public int DeleteCallCount { get; private set; }

        public Task<int> CreateUserAsync(VendorUserUpsertDto request, CancellationToken cancellationToken)
        {
            CreateCallCount++;
            if (ThrowOnCreate)
            {
                throw new VendorIntegrationException("Vendor create failed.");
            }

            return Task.FromResult(NextCreatedUserId);
        }

        public Task UpdateUserAsync(int vendorUserId, VendorUserUpsertDto request, CancellationToken cancellationToken)
        {
            UpdateCallCount++;
            return Task.CompletedTask;
        }

        public Task DeleteUserAsync(int vendorUserId, CancellationToken cancellationToken)
        {
            DeleteCallCount++;
            return Task.CompletedTask;
        }
    }
}
