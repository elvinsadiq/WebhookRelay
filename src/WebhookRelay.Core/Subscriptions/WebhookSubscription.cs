using System.Security.Cryptography;

namespace WebhookRelay.Core.Subscriptions;

public sealed record WebhookSubscription(
    Guid Id,
    Uri CallbackUrl,
    string SigningSecret,
    IReadOnlySet<string> EventTypes,
    bool IsActive,
    DateTimeOffset CreatedAtUtc)
{
    public static WebhookSubscription Create(
        Uri callbackUrl,
        IEnumerable<string> eventTypes,
        DateTimeOffset createdAtUtc,
        string? signingSecret = null)
    {
        var normalizedEvents = new HashSet<string>(
            eventTypes
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var resolvedSecret = string.IsNullOrWhiteSpace(signingSecret)
            ? GenerateSigningSecret()
            : signingSecret.Trim();

        return new WebhookSubscription(
            Guid.NewGuid(),
            callbackUrl,
            resolvedSecret,
            normalizedEvents,
            IsActive: true,
            createdAtUtc);
    }

    public bool MatchesEventType(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return false;
        }

        return EventTypes.Contains("*") || EventTypes.Contains(eventType.Trim());
    }

    public static string GenerateSigningSecret() =>
        $"whsec_{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24))}";

    public string GetMaskedSecret()
    {
        if (SigningSecret.Length < 16)
        {
            return "****";
        }

        return $"{SigningSecret[..10]}...{SigningSecret[^4..]}";
    }
}
