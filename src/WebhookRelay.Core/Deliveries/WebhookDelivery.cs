namespace WebhookRelay.Core.Deliveries;

public sealed record WebhookDelivery(
    Guid Id,
    Guid EventId,
    Guid SubscriptionId,
    string EventType,
    string PayloadJson,
    DeliveryStatus Status,
    int AttemptCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    IReadOnlyList<DeliveryAttempt> Attempts)
{
    public static WebhookDelivery CreatePending(
        Guid eventId,
        Guid subscriptionId,
        string eventType,
        string payloadJson,
        DateTimeOffset createdAtUtc) =>
        new(
            Guid.NewGuid(),
            eventId,
            subscriptionId,
            eventType,
            payloadJson,
            DeliveryStatus.Pending,
            AttemptCount: 0,
            createdAtUtc,
            CompletedAtUtc: null,
            Attempts: []);
}
