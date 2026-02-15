namespace FakeStoreGateway.Api.Infrastructure.Vendor.Users;

public interface IFakeStoreUserClient
{
    Task<int> CreateUserAsync(VendorUserUpsertDto request, CancellationToken cancellationToken);
    Task UpdateUserAsync(int vendorUserId, VendorUserUpsertDto request, CancellationToken cancellationToken);
    Task DeleteUserAsync(int vendorUserId, CancellationToken cancellationToken);
}
