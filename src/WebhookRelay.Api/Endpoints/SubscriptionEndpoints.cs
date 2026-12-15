using Microsoft.AspNetCore.Http.HttpResults;
using WebhookRelay.Core.Subscriptions;

namespace WebhookRelay.Api.Endpoints;

public sealed class SubscriptionEndpoints : IEndpointGroup
{
    private const int MaxEventTypes = 32;
    private const int MinSecretLength = 16;
    private const int MaxSecretLength = 128;

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/subscriptions")
            .WithTags("Subscriptions");

        group.MapPost("", CreateSubscription)
            .WithName("CreateSubscription")
            .WithSummary("Register a webhook subscription");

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

    private static Results<Created<SubscriptionCreatedResponse>, ValidationProblem> CreateSubscription(
        CreateSubscriptionRequest request,
        ISubscriptionStore store,
        TimeProvider timeProvider)
    {
        var errors = ValidateCreateRequest(request, out var callbackUri, out var normalizedEvents);
        if (errors.Count > 0 || callbackUri is null)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var subscription = WebhookSubscription.Create(
            callbackUri,
            normalizedEvents,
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

    private static Dictionary<string, string[]> ValidateCreateRequest(
        CreateSubscriptionRequest request,
        out Uri? callbackUri,
        out List<string> normalizedEvents)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        callbackUri = null;
        normalizedEvents = [];

        if (string.IsNullOrWhiteSpace(request.CallbackUrl) ||
            !Uri.TryCreate(request.CallbackUrl.Trim(), UriKind.Absolute, out var parsedUri) ||
            (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
        {
            errors["callbackUrl"] = ["CallbackUrl must be an absolute HTTP or HTTPS URL."];
        }
        else
        {
            callbackUri = parsedUri;
        }

        if (request.EventTypes is null || request.EventTypes.Count == 0)
        {
            errors["eventTypes"] = ["At least one event type is required."];
        }
        else if (request.EventTypes.Count > MaxEventTypes)
        {
            errors["eventTypes"] = [$"At most {MaxEventTypes} event types are allowed."];
        }
        else
        {
            normalizedEvents = request.EventTypes
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (normalizedEvents.Count == 0)
            {
                errors["eventTypes"] = ["At least one non-empty event type is required."];
            }
        }

        if (!string.IsNullOrEmpty(request.SigningSecret))
        {
            var trimmedLength = request.SigningSecret.Trim().Length;
            if (trimmedLength < MinSecretLength || trimmedLength > MaxSecretLength)
            {
                errors["signingSecret"] =
                    [$"SigningSecret must be between {MinSecretLength} and {MaxSecretLength} characters."];
            }
        }

        return errors;
    }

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
