using System.Text.Json;
using WebhookRelay.Api.Endpoints;
using WebhookRelay.Core.Validation;

namespace WebhookRelay.Api.Validation;

public sealed class IngestEventRequestValidator : IRequestValidator<IngestEventRequest>
{
    private const int MaxEventTypeLength = 128;

    public IReadOnlyDictionary<string, string[]> Validate(IngestEventRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(request.EventType))
        {
            errors["eventType"] = ["EventType is required."];
        }
        else
        {
            var trimmed = request.EventType.Trim();
            if (trimmed == "*")
            {
                errors["eventType"] = ["EventType cannot be a wildcard."];
            }
            else if (trimmed.Length > MaxEventTypeLength)
            {
                errors["eventType"] = [$"EventType must not exceed {MaxEventTypeLength} characters."];
            }
        }

        if (request.Payload.ValueKind != JsonValueKind.Object)
        {
            errors["payload"] = ["Payload must be a JSON object."];
        }

        return errors;
    }
}
