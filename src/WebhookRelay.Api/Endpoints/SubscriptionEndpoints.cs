using Microsoft.AspNetCore.Http.HttpResults;
using WebhookRelay.Api.Filters;
using WebhookRelay.Core.Subscriptions;

namespace WebhookRelay.Api.Endpoints;

public sealed class SubscriptionEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/subscriptions")
            .WithTags("Subscriptions");

        group.MapPost("", CreateSubscription)
            .WithName("CreateSubscription")
            .WithSummary("Register a webhook subscription")
            .WithRequestValidation<CreateSubscriptionRequest>();

        group.MapGet("", ListSubscriptions)
            .WithName("ListSubscriptions")
            .WithSummary("List registered webhook subscriptions");

        group.MapGet("/{id:guid}", GetSubscriptionById)
            .WithName("GetSubscriptionById")
            .WithSummary("Get a webhook subscription by ID");

        group.MapDelete("/{id:guid}", DeleteSubscription)
            .WithName("DeleteSubscription")
            .WithSummary("Delete a webhook subscription");
    }

    private static Created<SubscriptionCreatedResponse> CreateSubscription(
        CreateSubscriptionRequest request,
        ISubscriptionStore store,
        TimeProvider timeProvider)
    {
        var callbackUri = new Uri(request.CallbackUrl.Trim(), UriKind.Absolute);

        var subscription = WebhookSubscription.Create(
            callbackUri,
            request.EventTypes,
            timeProvider.GetUtcNow(),
            request.SigningSecret);

        store.Add(subscription);

        var response = new SubscriptionCreatedResponse(
            subscription.Id,
            subscription.CallbackUrl.ToString(),
            subscription.EventTypes.OrderBy(e => e, StringComparer.OrdinalIgnoreCase).ToArray(),
            subscription.SigningSecret,
            subscription.IsActive,
            subscription.CreatedAtUtc);

        return TypedResults.Created($"/api/v1/subscriptions/{subscription.Id}", response);
    }

    private static Ok<IReadOnlyList<SubscriptionResponse>> ListSubscriptions(ISubscriptionStore store)
    {
        IReadOnlyList<SubscriptionResponse> items = store.ListAll()
            .Select(ToReadResponse)
            .ToArray();

        return TypedResults.Ok(items);
    }

    private static Results<Ok<SubscriptionResponse>, NotFound> GetSubscriptionById(
        Guid id,
        ISubscriptionStore store)
    {
        var subscription = store.GetById(id);
        return subscription is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(ToReadResponse(subscription));
    }

    private static Results<NoContent, NotFound> DeleteSubscription(
        Guid id,
        ISubscriptionStore store) =>
        store.Remove(id)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static SubscriptionResponse ToReadResponse(WebhookSubscription subscription) =>
        new(
            subscription.Id,
            subscription.CallbackUrl.ToString(),
            subscription.EventTypes.OrderBy(e => e, StringComparer.OrdinalIgnoreCase).ToArray(),
            subscription.GetMaskedSecret(),
            subscription.IsActive,
            subscription.CreatedAtUtc);
}

public sealed record CreateSubscriptionRequest(
    string CallbackUrl,
    IReadOnlyList<string> EventTypes,
    string? SigningSecret = null);

public sealed record SubscriptionCreatedResponse(
    Guid Id,
    string CallbackUrl,
    IReadOnlyList<string> EventTypes,
    string SigningSecret,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record SubscriptionResponse(
    Guid Id,
    string CallbackUrl,
    IReadOnlyList<string> EventTypes,
    string MaskedSecret,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);
