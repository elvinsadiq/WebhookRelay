namespace WebhookRelay.Core.Deliveries;

public interface IDeliveryQueue
{
    bool TryEnqueue(Guid deliveryId);
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
    void Complete();
}
