using System.Text.Json;
using FakeStoreGateway.Api.Contracts.Accounts;
using FakeStoreGateway.Api.Contracts.Orders;
using FakeStoreGateway.Api.Services;
using FakeStoreGateway.Api.Services.Accounts;
using FakeStoreGateway.Api.Services.Orders;

namespace FakeStoreGateway.Api.AsyncProcessing;

public class BackgroundTaskWorker(
    IBackgroundTaskQueue taskQueue,
    IBackgroundOperationStore operationStore,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<BackgroundTaskWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CompletedOperationRetention = TimeSpan.FromDays(7);
    private const int MaxAttempts = 5;
    private DateTime _lastCleanupAtUtc = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            BackgroundOperationEntity? operation;

            try
            {
                operation = await taskQueue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (operation is null)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(300), stoppingToken);
                continue;
            }

            try
            {
                using var scope = serviceScopeFactory.CreateScope();
                var result = await DispatchAsync(operation, scope.ServiceProvider, stoppingToken);
                await operationStore.MarkSucceededAsync(operation.Id, result, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Background operation {OperationId} failed", operation.Id);
                if (operation.AttemptCount < MaxAttempts)
                {
                    var nextAttempt = DateTime.UtcNow.Add(GetBackoff(operation.AttemptCount));
                    await operationStore.MarkForRetryAsync(operation.Id, ex.Message, nextAttempt, stoppingToken);
                }
                else
                {
                    await operationStore.MarkDeadLetterAsync(operation.Id, ex.Message, stoppingToken);
                }
            }

            if (DateTime.UtcNow - _lastCleanupAtUtc >= TimeSpan.FromMinutes(10))
            {
                await operationStore.CleanupCompletedAsync(CompletedOperationRetention, stoppingToken);
                _lastCleanupAtUtc = DateTime.UtcNow;
            }
        }
    }

    private static async Task<BackgroundOperationResult?> DispatchAsync(
        BackgroundOperationEntity operation,
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken)
    {
        return operation.Type switch
        {
            "products.sync" => await HandleProductsSyncAsync(serviceProvider, cancellationToken),
            "accounts.create" => await HandleAccountCreateAsync(operation.PayloadJson, serviceProvider, cancellationToken),
            "accounts.update" => await HandleAccountUpdateAsync(operation.PayloadJson, serviceProvider, cancellationToken),
            "accounts.delete" => await HandleAccountDeleteAsync(operation.PayloadJson, serviceProvider, cancellationToken),
            "orders.create" => await HandleOrderCreateAsync(operation.PayloadJson, serviceProvider, cancellationToken),
            "orders.update" => await HandleOrderUpdateAsync(operation.PayloadJson, serviceProvider, cancellationToken),
            "orders.delete" => await HandleOrderDeleteAsync(operation.PayloadJson, serviceProvider, cancellationToken),
            "orders.execute" => await HandleOrderExecuteAsync(operation.PayloadJson, serviceProvider, cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported operation type '{operation.Type}'.")
        };
    }

    private static async Task<BackgroundOperationResult> HandleProductsSyncAsync(IServiceProvider serviceProvider, CancellationToken ct)
    {
        var service = serviceProvider.GetRequiredService<IProductSyncService>();
        var count = await service.SyncProductsAsync(ct);
        return new BackgroundOperationResult($"Synchronized {count} products.", null);
    }

    private static async Task<BackgroundOperationResult> HandleAccountCreateAsync(string payloadJson, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<AccountCreatePayload>(payloadJson)
                      ?? throw new InvalidOperationException("Invalid accounts.create payload.");

        var service = serviceProvider.GetRequiredService<IAccountService>();
        var created = await service.CreateAsync(payload.Request, ct);
        return new BackgroundOperationResult("Account created.", created.Id.ToString());
    }

    private static async Task<BackgroundOperationResult> HandleAccountUpdateAsync(string payloadJson, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<AccountUpdatePayload>(payloadJson)
                      ?? throw new InvalidOperationException("Invalid accounts.update payload.");

        var service = serviceProvider.GetRequiredService<IAccountService>();
        var updated = await service.UpdateAsync(payload.Id, payload.Request, ct)
                     ?? throw new InvalidOperationException("Account not found.");

        return new BackgroundOperationResult("Account updated.", updated.Id.ToString());
    }

    private static async Task<BackgroundOperationResult> HandleAccountDeleteAsync(string payloadJson, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<AccountDeletePayload>(payloadJson)
                      ?? throw new InvalidOperationException("Invalid accounts.delete payload.");

        var service = serviceProvider.GetRequiredService<IAccountService>();
        var deleted = await service.DeleteAsync(payload.Id, ct);
        if (!deleted)
        {
            throw new InvalidOperationException("Account not found.");
        }

        return new BackgroundOperationResult("Account deleted.", payload.Id.ToString());
    }

    private static async Task<BackgroundOperationResult> HandleOrderCreateAsync(string payloadJson, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<OrderCreatePayload>(payloadJson)
                      ?? throw new InvalidOperationException("Invalid orders.create payload.");

        var service = serviceProvider.GetRequiredService<IOrderService>();
        var created = await service.CreateAsync(payload.Request, ct);
        return new BackgroundOperationResult("Order created.", created.Id.ToString());
    }

    private static async Task<BackgroundOperationResult> HandleOrderUpdateAsync(string payloadJson, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<OrderUpdatePayload>(payloadJson)
                      ?? throw new InvalidOperationException("Invalid orders.update payload.");

        var service = serviceProvider.GetRequiredService<IOrderService>();
        var updated = await service.UpdateAsync(payload.Id, payload.Request, ct)
                     ?? throw new InvalidOperationException("Order not found.");

        return new BackgroundOperationResult("Order updated.", updated.Id.ToString());
    }

    private static async Task<BackgroundOperationResult> HandleOrderDeleteAsync(string payloadJson, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<OrderDeletePayload>(payloadJson)
                      ?? throw new InvalidOperationException("Invalid orders.delete payload.");

        var service = serviceProvider.GetRequiredService<IOrderService>();
        var deleted = await service.DeleteAsync(payload.Id, payload.Request, ct);
        if (!deleted)
        {
            throw new InvalidOperationException("Order not found.");
        }

        return new BackgroundOperationResult("Order deleted.", payload.Id.ToString());
    }

    private static async Task<BackgroundOperationResult> HandleOrderExecuteAsync(string payloadJson, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<OrderExecutePayload>(payloadJson)
                      ?? throw new InvalidOperationException("Invalid orders.execute payload.");

        var service = serviceProvider.GetRequiredService<IOrderService>();
        var executed = await service.ExecuteAsync(payload.Id, payload.Request.AccountId, ct)
                      ?? throw new InvalidOperationException("Order not found.");

        return new BackgroundOperationResult("Order executed.", executed.OrderId.ToString());
    }

    private sealed record AccountCreatePayload(CreateAccountRequest Request);
    private sealed record AccountUpdatePayload(int Id, UpdateAccountRequest Request);
    private sealed record AccountDeletePayload(int Id);
    private sealed record OrderCreatePayload(CreateOrderRequest Request);
    private sealed record OrderUpdatePayload(int Id, UpdateOrderRequest Request);
    private sealed record OrderDeletePayload(int Id, DeleteOrderRequest Request);
    private sealed record OrderExecutePayload(int Id, ExecuteOrderRequest Request);

    private static TimeSpan GetBackoff(int attemptCount)
    {
        var seconds = Math.Min(60, Math.Pow(2, Math.Max(1, attemptCount)));
        return TimeSpan.FromSeconds(seconds);
    }
}
