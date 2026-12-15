namespace WebhookRelay.Core.Subscriptions;

public interface ISubscriptionStore
{
    WebhookSubscription Add(WebhookSubscription subscription);
    WebhookSubscription? GetById(Guid id);
    IReadOnlyList<WebhookSubscription> ListAll();
    bool Remove(Guid id);
}
