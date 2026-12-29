using System.Security.Cryptography;
using System.Text;

namespace WebhookRelay.Core.Deliveries;

public sealed class HmacSha256WebhookSigner : IWebhookSigner
{
    public string ComputeSignature(string secret, long timestampUnixSeconds, string payloadJson)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes($"{timestampUnixSeconds}.{payloadJson}");
        var hash = HMACSHA256.HashData(keyBytes, payloadBytes);
        return $"sha256={Convert.ToHexStringLower(hash)}";
    }
}
