using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using WebhookRelay.Core.Configuration;

namespace WebhookRelay.Api.OpenApi;

public sealed class V1DocumentInfoTransformer(IOptions<RelayOptions> options)
    : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info ??= new OpenApiInfo();
        document.Info.Title = $"{options.Value.ServiceName} API";
        document.Info.Version = "v1";
        document.Info.Description =
            "Idempotent outbound webhook subscription, event ingestion, and signed delivery gateway.";

        return Task.CompletedTask;
    }
}
