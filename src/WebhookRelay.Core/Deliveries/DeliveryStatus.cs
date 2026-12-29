namespace WebhookRelay.Core.Deliveries;

public enum DeliveryStatus
{
    Pending,
    InProgress,
    Succeeded,
    DeadLettered
}
