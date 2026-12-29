namespace WebhookRelay.Core.Deliveries;

public sealed class JitteredExponentialBackoffPolicy : IRetryBackoffPolicy
{
    private readonly TimeSpan _baseDelay;
    private readonly TimeSpan _maxDelay;
    private readonly Func<double> _jitterSource;

    public JitteredExponentialBackoffPolicy(
        TimeSpan baseDelay,
        TimeSpan maxDelay,
        Func<double>? jitterSource = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(baseDelay, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDelay, baseDelay);

        _baseDelay = baseDelay;
        _maxDelay = maxDelay;
        _jitterSource = jitterSource ?? Random.Shared.NextDouble;
    }

    public TimeSpan GetDelay(int failedAttemptNumber)
    {
        var exponent = Math.Max(0, failedAttemptNumber - 1);
        var rawMs = _baseDelay.TotalMilliseconds * (1 << exponent);
        var cappedMs = Math.Min(rawMs, _maxDelay.TotalMilliseconds);
        var jitterFactor = 0.75 + (_jitterSource() * 0.5);
        return TimeSpan.FromMilliseconds(cappedMs * jitterFactor);
    }
}
