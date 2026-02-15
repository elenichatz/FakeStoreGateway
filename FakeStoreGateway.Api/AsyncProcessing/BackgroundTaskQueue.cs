namespace FakeStoreGateway.Api.AsyncProcessing;

public class BackgroundTaskQueue(IBackgroundOperationStore operationStore) : IBackgroundTaskQueue
{
    public Task<BackgroundOperation> EnqueueAsync(string type, string payloadJson, CancellationToken cancellationToken)
    {
        return operationStore.CreateAsync(type, payloadJson, cancellationToken);
    }

    public Task<BackgroundOperationEntity?> DequeueAsync(CancellationToken cancellationToken)
    {
        return operationStore.ClaimNextPendingAsync(cancellationToken);
    }
}
