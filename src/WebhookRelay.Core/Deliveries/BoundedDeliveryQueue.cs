using System.Threading.Channels;

namespace WebhookRelay.Core.Deliveries;

public sealed class BoundedDeliveryQueue : IDeliveryQueue
{
    private readonly Channel<Guid> _channel;

    public BoundedDeliveryQueue(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);

        _channel = Channel.CreateBounded<Guid>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        });
    }

    public bool TryEnqueue(Guid deliveryId) =>
        _channel.Writer.TryWrite(deliveryId);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);

    public void Complete() =>
        _channel.Writer.TryComplete();
}
