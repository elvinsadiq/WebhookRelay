namespace WebhookRelay.Core.Deliveries;

public interface IDeliveryStore
{
    void Add(WebhookDelivery delivery);
    WebhookDelivery? GetById(Guid id);
    bool TryUpdate(Guid id, Func<WebhookDelivery, WebhookDelivery> updater, out WebhookDelivery? updated);
}
