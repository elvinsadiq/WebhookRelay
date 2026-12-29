namespace WebhookRelay.Core.Deliveries;

public sealed record DeliveryAttempt(
    int AttemptNumber,
    DateTimeOffset AttemptedAtUtc,
    int? HttpStatusCode,
    string? ErrorMessage,
    long DurationMs);
