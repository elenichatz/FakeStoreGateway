using FakeStoreGateway.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FakeStoreGateway.Api.AsyncProcessing;

public class DurableBackgroundOperationStore(IServiceScopeFactory scopeFactory) : IBackgroundOperationStore
{
    public async Task<BackgroundOperation> CreateAsync(string type, string payloadJson, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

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

        db.BackgroundOperations.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return ToModel(entity);
    }

    public async Task<BackgroundOperation?> GetAsync(Guid operationId, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var entity = await db.BackgroundOperations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == operationId, cancellationToken);

        return entity is null ? null : ToModel(entity);
    }

    public async Task<BackgroundOperationEntity?> ClaimNextPendingAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var entity = await db.BackgroundOperations
            .Where(x => x.Status == BackgroundOperationStatus.Pending)
            .Where(x => !x.NextAttemptAtUtc.HasValue || x.NextAttemptAtUtc.Value <= DateTime.UtcNow)
            .OrderBy(x => x.SubmittedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            return null;
        }

        entity.Status = BackgroundOperationStatus.InProgress;
        entity.StartedAtUtc = DateTime.UtcNow;
        entity.AttemptCount += 1;
        entity.NextAttemptAtUtc = null;

        await db.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task MarkSucceededAsync(Guid operationId, BackgroundOperationResult? result, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var entity = await db.BackgroundOperations.SingleOrDefaultAsync(x => x.Id == operationId, cancellationToken);
        if (entity is null)
        {
            return;
        }

        entity.Status = BackgroundOperationStatus.Succeeded;
        entity.CompletedAtUtc = DateTime.UtcNow;
        entity.Message = result?.Message;
        entity.ResourceId = result?.ResourceId;
        entity.Error = null;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailedAsync(Guid operationId, string error, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var entity = await db.BackgroundOperations.SingleOrDefaultAsync(x => x.Id == operationId, cancellationToken);
        if (entity is null)
        {
            return;
        }

        entity.Status = BackgroundOperationStatus.Failed;
        entity.CompletedAtUtc = DateTime.UtcNow;
        entity.Error = error;
        entity.NextAttemptAtUtc = null;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkForRetryAsync(Guid operationId, string error, DateTime nextAttemptAtUtc, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var entity = await db.BackgroundOperations.SingleOrDefaultAsync(x => x.Id == operationId, cancellationToken);
        if (entity is null)
        {
            return;
        }

        entity.Status = BackgroundOperationStatus.Pending;
        entity.Error = error;
        entity.NextAttemptAtUtc = nextAttemptAtUtc;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkDeadLetterAsync(Guid operationId, string error, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var entity = await db.BackgroundOperations.SingleOrDefaultAsync(x => x.Id == operationId, cancellationToken);
        if (entity is null)
        {
            return;
        }

        entity.Status = BackgroundOperationStatus.DeadLetter;
        entity.CompletedAtUtc = DateTime.UtcNow;
        entity.Error = error;
        entity.NextAttemptAtUtc = null;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task CleanupCompletedAsync(TimeSpan retention, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var cutoff = DateTime.UtcNow.Subtract(retention);
        var stale = await db.BackgroundOperations
            .Where(x =>
                (x.Status == BackgroundOperationStatus.Succeeded || x.Status == BackgroundOperationStatus.Failed || x.Status == BackgroundOperationStatus.DeadLetter) &&
                x.CompletedAtUtc.HasValue &&
                x.CompletedAtUtc.Value < cutoff)
            .ToListAsync(cancellationToken);

        if (stale.Count == 0)
        {
            return;
        }

        db.BackgroundOperations.RemoveRange(stale);
        await db.SaveChangesAsync(cancellationToken);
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
            Error = entity.Error
            ,
            AttemptCount = entity.AttemptCount,
            NextAttemptAtUtc = entity.NextAttemptAtUtc
        };
    }
}
