namespace WebhookRelay.Core.Idempotency;

public interface IIdempotencyStore
{
    Task<IdempotencyAcquisitionResult> AcquireAsync(
        string key,
        string requestHash,
        CancellationToken cancellationToken);

    void Complete(string key, IdempotencyRecord record);
    void Release(string key);
}
