namespace FakeStoreGateway.Api.AsyncProcessing;

public enum BackgroundOperationStatus
{
    Pending = 1,
    InProgress = 2,
    Succeeded = 3,
    Failed = 4,
    DeadLetter = 5
}

public class BackgroundOperation
{
    public Guid Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public BackgroundOperationStatus Status { get; init; }
    public DateTime SubmittedAtUtc { get; init; }
    public DateTime? StartedAtUtc { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
    public string? Message { get; init; }
    public string? ResourceId { get; init; }
    public string? Error { get; init; }
    public int AttemptCount { get; init; }
    public DateTime? NextAttemptAtUtc { get; init; }
}

public record BackgroundOperationResult(string? Message = null, string? ResourceId = null);

public class BackgroundOperationEntity
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public BackgroundOperationStatus Status { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? Message { get; set; }
    public string? ResourceId { get; set; }
    public string? Error { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
}
