using System.Collections.Concurrent;

namespace FakeStoreGateway.Api.AsyncProcessing;

public class InMemoryBackgroundOperationStore : IBackgroundOperationStore
{
    private readonly ConcurrentDictionary<Guid, BackgroundOperationEntity> _operations = new();

    public Task<BackgroundOperation> CreateAsync(string type, string payloadJson, CancellationToken cancellationToken)
    {
        var entity = new BackgroundOperationEntity
        {
            Id = Guid.NewGuid(),
            Type = type,
            PayloadJson = payloadJson,
            Status = BackgroundOperationStatus.Pending,
            SubmittedAtUtc = DateTime.UtcNow,
            AttemptCount = 0,
            NextAttemptAtUtc = DateTime.UtcNow
        };

        _operations[entity.Id] = entity;
        return Task.FromResult(ToModel(entity));
    }

    public Task<BackgroundOperation?> GetAsync(Guid operationId, CancellationToken cancellationToken)
    {
        var found = _operations.TryGetValue(operationId, out var entity)
            ? ToModel(entity!)
            : null;

        return Task.FromResult(found);
    }

    public Task<BackgroundOperationEntity?> ClaimNextPendingAsync(CancellationToken cancellationToken)
    {
        var entity = _operations.Values
            .Where(x => x.Status == BackgroundOperationStatus.Pending)
            .Where(x => !x.NextAttemptAtUtc.HasValue || x.NextAttemptAtUtc.Value <= DateTime.UtcNow)
            .OrderBy(x => x.SubmittedAtUtc)
            .FirstOrDefault();

        if (entity is not null)
        {
            entity.Status = BackgroundOperationStatus.InProgress;
            entity.StartedAtUtc = DateTime.UtcNow;
            entity.AttemptCount += 1;
            entity.NextAttemptAtUtc = null;
        }

        return Task.FromResult(entity);
    }

    public Task MarkSucceededAsync(Guid operationId, BackgroundOperationResult? result, CancellationToken cancellationToken)
    {
        if (_operations.TryGetValue(operationId, out var entity))
        {
            entity.Status = BackgroundOperationStatus.Succeeded;
            entity.CompletedAtUtc = DateTime.UtcNow;
            entity.Message = result?.Message;
            entity.ResourceId = result?.ResourceId;
            entity.Error = null;
        }

        return Task.CompletedTask;
    }

    public Task MarkFailedAsync(Guid operationId, string error, CancellationToken cancellationToken)
    {
        if (_operations.TryGetValue(operationId, out var entity))
        {
            entity.Status = BackgroundOperationStatus.Failed;
            entity.CompletedAtUtc = DateTime.UtcNow;
            entity.Error = error;
            entity.NextAttemptAtUtc = null;
        }

        return Task.CompletedTask;
    }

    public Task MarkForRetryAsync(Guid operationId, string error, DateTime nextAttemptAtUtc, CancellationToken cancellationToken)
    {
        if (_operations.TryGetValue(operationId, out var entity))
        {
            entity.Status = BackgroundOperationStatus.Pending;
            entity.Error = error;
            entity.NextAttemptAtUtc = nextAttemptAtUtc;
        }

        return Task.CompletedTask;
    }

    public Task MarkDeadLetterAsync(Guid operationId, string error, CancellationToken cancellationToken)
    {
        if (_operations.TryGetValue(operationId, out var entity))
        {
            entity.Status = BackgroundOperationStatus.DeadLetter;
            entity.CompletedAtUtc = DateTime.UtcNow;
            entity.Error = error;
            entity.NextAttemptAtUtc = null;
        }

        return Task.CompletedTask;
    }

    public Task CleanupCompletedAsync(TimeSpan retention, CancellationToken cancellationToken)
    {
        var cutoff = DateTime.UtcNow.Subtract(retention);
        var toDelete = _operations
            .Where(x =>
                (x.Value.Status == BackgroundOperationStatus.Succeeded || x.Value.Status == BackgroundOperationStatus.Failed || x.Value.Status == BackgroundOperationStatus.DeadLetter) &&
                x.Value.CompletedAtUtc.HasValue &&
                x.Value.CompletedAtUtc.Value < cutoff)
            .Select(x => x.Key)
            .ToList();

        foreach (var key in toDelete)
        {
            _operations.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }

    private static BackgroundOperation ToModel(BackgroundOperationEntity entity)
    {
        return new BackgroundOperation
        {
            Id = entity.Id,
            Type = entity.Type,
            Status = entity.Status,
            SubmittedAtUtc = entity.SubmittedAtUtc,
            StartedAtUtc = entity.StartedAtUtc,
            CompletedAtUtc = entity.CompletedAtUtc,
            Message = entity.Message,
            ResourceId = entity.ResourceId,
            Error = entity.Error,
            AttemptCount = entity.AttemptCount,
            NextAttemptAtUtc = entity.NextAttemptAtUtc
        };
    }
}
