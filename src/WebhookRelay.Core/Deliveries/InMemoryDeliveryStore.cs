using System.Collections.Concurrent;

namespace WebhookRelay.Core.Deliveries;

public sealed class InMemoryDeliveryStore : IDeliveryStore
{
    private readonly ConcurrentDictionary<Guid, WebhookDelivery> _deliveries = new();

    public void Add(WebhookDelivery delivery)
    {
        _deliveries[delivery.Id] = delivery;
    }

    public WebhookDelivery? GetById(Guid id) =>
        _deliveries.TryGetValue(id, out var delivery) ? delivery : null;

    public bool TryUpdate(Guid id, Func<WebhookDelivery, WebhookDelivery> updater, out WebhookDelivery? updated)
    {
        while (_deliveries.TryGetValue(id, out var current))
        {
            var next = updater(current);
            if (_deliveries.TryUpdate(id, next, current))
            {
                updated = next;
                return true;
            }
        }

        updated = null;
        return false;
    }
}
