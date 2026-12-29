namespace WebhookRelay.Core.Deliveries;

public interface IRetryBackoffPolicy
{
    TimeSpan GetDelay(int failedAttemptNumber);
}
