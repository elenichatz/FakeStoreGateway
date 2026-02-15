namespace FakeStoreGateway.Api.AsyncProcessing;

public interface IBackgroundTaskQueue
{
    Task<BackgroundOperation> EnqueueAsync(string type, string payloadJson, CancellationToken cancellationToken);
    Task<BackgroundOperationEntity?> DequeueAsync(CancellationToken cancellationToken);
}
