using System.Collections.Concurrent;

namespace WebhookRelay.Core.Idempotency;

public sealed class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, PendingEntry> _entries = new(StringComparer.Ordinal);

    public async Task<IdempotencyAcquisitionResult> AcquireAsync(
        string key,
        string requestHash,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var candidate = new PendingEntry(requestHash);
            if (_entries.TryAdd(key, candidate))
            {
                return new IdempotencyAcquisitionResult(IdempotencyAcquisitionStatus.Acquired);
            }

            if (!_entries.TryGetValue(key, out var existing))
            {
                continue;
            }

            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                return new IdempotencyAcquisitionResult(IdempotencyAcquisitionStatus.PayloadMismatch);
            }

            // Await in-flight owner rather than running duplicate side effects concurrently.
            var completed = await existing.Completion.Task.WaitAsync(cancellationToken);
            if (completed is not null)
            {
                return new IdempotencyAcquisitionResult(IdempotencyAcquisitionStatus.Replayed, completed);
            }
        }
    }

    public void Complete(string key, IdempotencyRecord record)
    {
        if (_entries.TryGetValue(key, out var entry))
        {
            entry.Completion.TrySetResult(record);
        }
    }

    public void Release(string key)
    {
        if (_entries.TryRemove(key, out var entry))
        {
            entry.Completion.TrySetResult(null);
        }
    }

    private sealed class PendingEntry(string requestHash)
    {
        public string RequestHash { get; } = requestHash;
        public TaskCompletionSource<IdempotencyRecord?> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
