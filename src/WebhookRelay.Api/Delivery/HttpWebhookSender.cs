using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using WebhookRelay.Core.Configuration;
using WebhookRelay.Core.Deliveries;

namespace WebhookRelay.Api.Delivery;

public sealed class HttpWebhookSender(
    HttpClient httpClient,
    IOptions<RelayOptions> options) : IWebhookSender
{
    public const string DeliveryIdHeader = "X-Webhook-Delivery-Id";
    public const string EventTypeHeader = "X-Webhook-Event-Type";
    public const string TimestampHeader = "X-Webhook-Timestamp";
    public const string SignatureHeader = "X-Webhook-Signature-256";

    public async Task<WebhookSendResult> SendAsync(
        WebhookSendRequest request,
        CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, request.CallbackUrl)
        {
            Content = new StringContent(request.PayloadJson, Encoding.UTF8, "application/json")
        };

        message.Headers.TryAddWithoutValidation(DeliveryIdHeader, request.DeliveryId.ToString("D"));
        message.Headers.TryAddWithoutValidation(EventTypeHeader, request.EventType);
        message.Headers.TryAddWithoutValidation(TimestampHeader, request.TimestampUnixSeconds.ToString());
        message.Headers.TryAddWithoutValidation(SignatureHeader, request.Signature);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(options.Value.DeliveryTimeoutSeconds));

        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            using var response = await httpClient.SendAsync(
                message,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);

            var elapsedMs = GetElapsedMilliseconds(startedAt);
            var statusCode = (int)response.StatusCode;

            return new WebhookSendResult(
                response.IsSuccessStatusCode,
                statusCode,
                response.IsSuccessStatusCode ? null : $"HTTP {statusCode}",
                elapsedMs);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new WebhookSendResult(
                false,
                null,
                "Request timed out.",
                GetElapsedMilliseconds(startedAt));
        }
        catch (HttpRequestException ex)
        {
            return new WebhookSendResult(
                false,
                ex.StatusCode is { } code ? (int)code : null,
                ex.Message,
                GetElapsedMilliseconds(startedAt));
        }
    }

    private static long GetElapsedMilliseconds(long startedAt) =>
        (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
}
