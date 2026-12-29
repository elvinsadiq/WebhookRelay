using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using WebhookRelay.Api.Filters;
using WebhookRelay.Core.Deliveries;
using WebhookRelay.Core.Subscriptions;

namespace WebhookRelay.Api.Endpoints;

public sealed class EventEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/events", IngestEvent)
            .WithTags("Events")
            .WithName("IngestEvent")
            .WithSummary("Ingest an event for webhook delivery")
            .WithDescription("Matches active subscriptions, records pending deliveries, and enqueues them onto the bounded dispatch channel.")
            .WithRequestValidation<IngestEventRequest>()
            .WithIdempotencyKey<IngestEventRequest>()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static Results<Accepted<EventAcceptedResponse>, ProblemHttpResult> IngestEvent(
        IngestEventRequest request,
        ISubscriptionStore subscriptionStore,
        IDeliveryStore deliveryStore,
        IDeliveryQueue queue,
        TimeProvider timeProvider)
    {
        var eventType = request.EventType.Trim();
        var matching = subscriptionStore.ListAll()
            .Where(s => s.IsActive && s.MatchesEventType(eventType))
            .ToArray();

        var eventId = Guid.NewGuid();
        var acceptedAt = timeProvider.GetUtcNow();
        var payloadJson = request.Payload.GetRawText();
        var deliveryIds = new List<Guid>(matching.Length);

        foreach (var subscription in matching)
        {
            var delivery = WebhookDelivery.CreatePending(
                eventId,
                subscription.Id,
                eventType,
                payloadJson,
                acceptedAt);

            deliveryStore.Add(delivery);

            if (!queue.TryEnqueue(delivery.Id))
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Delivery queue saturated",
                    detail: "The outbound delivery queue is currently at capacity. Retry after a short delay.");
            }

            deliveryIds.Add(delivery.Id);
        }

        var response = new EventAcceptedResponse(
            eventId,
            eventType,
            deliveryIds.Count,
            deliveryIds,
            acceptedAt);

        return TypedResults.Accepted((string?)null, response);
    }
}

public sealed record IngestEventRequest(string EventType, JsonElement Payload);

public sealed record EventAcceptedResponse(
    Guid EventId,
    string EventType,
    int MatchedSubscriptions,
    IReadOnlyList<Guid> DeliveryIds,
    DateTimeOffset AcceptedAtUtc);
