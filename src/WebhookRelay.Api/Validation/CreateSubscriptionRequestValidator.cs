using WebhookRelay.Api.Endpoints;
using WebhookRelay.Core.Validation;

namespace WebhookRelay.Api.Validation;

public sealed class CreateSubscriptionRequestValidator : IRequestValidator<CreateSubscriptionRequest>
{
    private const int MaxEventTypes = 32;
    private const int MinSecretLength = 16;
    private const int MaxSecretLength = 128;

    public IReadOnlyDictionary<string, string[]> Validate(CreateSubscriptionRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(request.CallbackUrl) ||
            !Uri.TryCreate(request.CallbackUrl.Trim(), UriKind.Absolute, out var parsedUri) ||
            (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
        {
            errors["callbackUrl"] = ["CallbackUrl must be an absolute HTTP or HTTPS URL."];
        }

        if (request.EventTypes is null || request.EventTypes.Count == 0)
        {
            errors["eventTypes"] = ["At least one event type is required."];
        }
        else if (request.EventTypes.Count > MaxEventTypes)
        {
            errors["eventTypes"] = [$"At most {MaxEventTypes} event types are allowed."];
        }
        else if (!request.EventTypes.Any(e => !string.IsNullOrWhiteSpace(e)))
        {
            errors["eventTypes"] = ["At least one non-empty event type is required."];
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
}
