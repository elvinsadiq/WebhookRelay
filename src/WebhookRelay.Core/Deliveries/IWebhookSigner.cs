namespace WebhookRelay.Core.Deliveries;

public interface IWebhookSigner
{
    string ComputeSignature(string secret, long timestampUnixSeconds, string payloadJson);
}
