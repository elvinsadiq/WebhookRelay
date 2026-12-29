using Microsoft.Extensions.Options;
using WebhookRelay.Core.Configuration;
using WebhookRelay.Core.Deliveries;
using WebhookRelay.Core.Subscriptions;

namespace WebhookRelay.Api.Delivery;

public sealed class DeliveryWorkerService(
    IDeliveryQueue queue,
    IDeliveryStore deliveryStore,
    ISubscriptionStore subscriptionStore,
    IWebhookSigner signer,
    IWebhookSender sender,
    IRetryBackoffPolicy backoffPolicy,
    IOptions<RelayOptions> options,
    TimeProvider timeProvider,
    ILogger<DeliveryWorkerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var deliveryId in queue.DequeueAllAsync(stoppingToken))
            {
                await ProcessDeliveryAsync(deliveryId, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ProcessDeliveryAsync(Guid deliveryId, CancellationToken cancellationToken)
    {
        var delivery = deliveryStore.GetById(deliveryId);
        if (delivery is null)
        {
            return;
        }

        var subscription = subscriptionStore.GetById(delivery.SubscriptionId);
        if (subscription is null || !subscription.IsActive)
        {
            deliveryStore.TryUpdate(
                deliveryId,
                current => current with
                {
                    Status = DeliveryStatus.DeadLettered,
                    CompletedAtUtc = timeProvider.GetUtcNow()
                },
                out _);
            return;
        }

        deliveryStore.TryUpdate(
            deliveryId,
            current => current with { Status = DeliveryStatus.InProgress },
            out _);

        var maxAttempts = options.Value.MaxDeliveryAttempts;
        for (var attemptNumber = 1; attemptNumber <= maxAttempts; attemptNumber++)
        {
            var attemptedAt = timeProvider.GetUtcNow();
            var timestamp = attemptedAt.ToUnixTimeSeconds();
            var signature = signer.ComputeSignature(subscription.SigningSecret, timestamp, delivery.PayloadJson);

            var result = await sender.SendAsync(
                new WebhookSendRequest(
                    delivery.Id,
                    subscription.CallbackUrl,
                    delivery.EventType,
                    delivery.PayloadJson,
                    timestamp,
                    signature),
                cancellationToken);

            var attempt = new DeliveryAttempt(
                attemptNumber,
                attemptedAt,
                result.HttpStatusCode,
                result.ErrorMessage,
                result.DurationMs);

            deliveryStore.TryUpdate(
                deliveryId,
                current => current with
                {
                    AttemptCount = current.Attempts.Count + 1,
                    Attempts = [.. current.Attempts, attempt]
                },
                out _);

            if (result.Succeeded)
            {
                deliveryStore.TryUpdate(
                    deliveryId,
                    current => current with
                    {
                        Status = DeliveryStatus.Succeeded,
                        CompletedAtUtc = timeProvider.GetUtcNow()
                    },
                    out _);

                logger.LogInformation(
                    "Delivered webhook {DeliveryId} for {EventType} on attempt {AttemptNumber}",
                    delivery.Id,
                    delivery.EventType,
                    attemptNumber);
                return;
            }

            if (attemptNumber < maxAttempts)
            {
                var delay = backoffPolicy.GetDelay(attemptNumber);
                await Task.Delay(delay, timeProvider, cancellationToken);
            }
        }

        deliveryStore.TryUpdate(
            deliveryId,
            current => current with
            {
                Status = DeliveryStatus.DeadLettered,
                CompletedAtUtc = timeProvider.GetUtcNow()
            },
            out _);

        logger.LogWarning(
            "Dead-lettered webhook {DeliveryId} for {EventType} after {MaxAttempts} attempts",
            delivery.Id,
            delivery.EventType,
            maxAttempts);
    }
}
