namespace FakeStoreGateway.Api.Contracts.Operations;

public record OperationStatusResponse(
    Guid OperationId,
    string Type,
    string Status,
    int AttemptCount,
    DateTime? NextAttemptAtUtc,
    DateTime SubmittedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    string? Message,
    string? ResourceId,
    string? Error);
