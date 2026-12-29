using Microsoft.AspNetCore.Http.HttpResults;
using WebhookRelay.Core.Deliveries;

namespace WebhookRelay.Api.Endpoints;

public sealed class DeliveryEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/deliveries/{id:guid}", GetDeliveryById)
            .WithTags("Deliveries")
            .WithName("GetDeliveryById")
            .WithSummary("Get webhook delivery status and attempt history");
    }

    private static Results<Ok<DeliveryResponse>, NotFound> GetDeliveryById(
        Guid id,
        IDeliveryStore deliveryStore)
    {
        var delivery = deliveryStore.GetById(id);
        if (delivery is null)
        {
            return TypedResults.NotFound();
        }

        var response = new DeliveryResponse(
            delivery.Id,
            delivery.EventId,
            delivery.SubscriptionId,
            delivery.EventType,
            delivery.Status.ToString(),
            delivery.AttemptCount,
            delivery.CreatedAtUtc,
            delivery.CompletedAtUtc,
            delivery.Attempts
                .Select(a => new DeliveryAttemptResponse(
                    a.AttemptNumber,
                    a.AttemptedAtUtc,
                    a.HttpStatusCode,
                    a.ErrorMessage,
                    a.DurationMs))
                .ToArray());

        return TypedResults.Ok(response);
    }
}

public sealed record DeliveryResponse(
    Guid Id,
    Guid EventId,
    Guid SubscriptionId,
    string EventType,
    string Status,
    int AttemptCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    IReadOnlyList<DeliveryAttemptResponse> Attempts);

public sealed record DeliveryAttemptResponse(
    int AttemptNumber,
    DateTimeOffset AttemptedAtUtc,
    int? HttpStatusCode,
    string? ErrorMessage,
    long DurationMs);
