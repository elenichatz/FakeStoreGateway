namespace FakeStoreGateway.Api.AsyncProcessing;

public interface IBackgroundOperationStore
{
    Task<BackgroundOperation> CreateAsync(string type, string payloadJson, CancellationToken cancellationToken);
    Task<BackgroundOperation?> GetAsync(Guid operationId, CancellationToken cancellationToken);
    Task<BackgroundOperationEntity?> ClaimNextPendingAsync(CancellationToken cancellationToken);
    Task MarkSucceededAsync(Guid operationId, BackgroundOperationResult? result, CancellationToken cancellationToken);
    Task MarkFailedAsync(Guid operationId, string error, CancellationToken cancellationToken);
    Task MarkForRetryAsync(Guid operationId, string error, DateTime nextAttemptAtUtc, CancellationToken cancellationToken);
    Task MarkDeadLetterAsync(Guid operationId, string error, CancellationToken cancellationToken);
    Task CleanupCompletedAsync(TimeSpan retention, CancellationToken cancellationToken);
}
