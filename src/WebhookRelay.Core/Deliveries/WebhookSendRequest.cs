namespace WebhookRelay.Core.Deliveries;

public sealed record WebhookSendRequest(
    Guid DeliveryId,
    Uri CallbackUrl,
    string EventType,
    string PayloadJson,
    long TimestampUnixSeconds,
    string Signature);

public sealed record WebhookSendResult(
    bool Succeeded,
    int? HttpStatusCode,
    string? ErrorMessage,
    long DurationMs);
