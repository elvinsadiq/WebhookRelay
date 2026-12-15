using System.Collections.Concurrent;

namespace WebhookRelay.Core.Subscriptions;

public sealed class InMemorySubscriptionStore : ISubscriptionStore
{
    private readonly ConcurrentDictionary<Guid, WebhookSubscription> _subscriptions = new();

    public WebhookSubscription Add(WebhookSubscription subscription)
    {
        _subscriptions[subscription.Id] = subscription;
        return subscription;
    }

    public WebhookSubscription? GetById(Guid id) =>
        _subscriptions.TryGetValue(id, out var subscription) ? subscription : null;

    public IReadOnlyList<WebhookSubscription> ListAll() =>
        _subscriptions.Values
            .OrderByDescending(s => s.CreatedAtUtc)
            .ToArray();

    public bool Remove(Guid id) =>
        _subscriptions.TryRemove(id, out _);
}
