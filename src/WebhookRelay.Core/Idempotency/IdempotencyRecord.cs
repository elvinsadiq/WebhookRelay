namespace WebhookRelay.Core.Idempotency;

public sealed record IdempotencyRecord(
    string Key,
    string RequestHash,
    int StatusCode,
    string ResponseBodyJson,
    DateTimeOffset CreatedAtUtc);

public enum IdempotencyAcquisitionStatus
{
    Acquired,
    Replayed,
    PayloadMismatch
}

public sealed record IdempotencyAcquisitionResult(
    IdempotencyAcquisitionStatus Status,
    IdempotencyRecord? ExistingRecord = null);
