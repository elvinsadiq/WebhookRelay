using System.ComponentModel.DataAnnotations;

namespace WebhookRelay.Core.Configuration;

public sealed class RelayOptions
{
    public const string SectionName = "Relay";

    [Required]
    [MinLength(1)]
    public string ServiceName { get; init; } = "WebhookRelay";

    [Required]
    [MinLength(16)]
    public string ApiKey { get; init; } = string.Empty;

    [Range(16, 65536)]
    public int QueueCapacity { get; init; } = 1024;

    [Range(1, 10)]
    public int MaxDeliveryAttempts { get; init; } = 5;

    [Range(1, 120)]
    public int DeliveryTimeoutSeconds { get; init; } = 10;

    [Range(10, 60000)]
    public int BaseRetryDelayMs { get; init; } = 250;

    [Range(100, 300000)]
    public int MaxRetryDelayMs { get; init; } = 10000;

    public bool EnableApiDocs { get; init; } = true;
}
