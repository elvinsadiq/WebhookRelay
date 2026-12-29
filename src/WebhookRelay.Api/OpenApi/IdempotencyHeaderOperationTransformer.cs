using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using WebhookRelay.Api.Filters;

namespace WebhookRelay.Api.OpenApi;

public sealed class IdempotencyHeaderOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var requiresIdempotency = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<RequiresIdempotencyKeyMetadata>()
            .Any();

        if (!requiresIdempotency)
        {
            return Task.CompletedTask;
        }

        operation.Parameters ??= [];

        var alreadyDocumented = operation.Parameters.Any(p =>
            p.In == ParameterLocation.Header &&
            string.Equals(p.Name, IdempotencyHeaders.Key, StringComparison.OrdinalIgnoreCase));

        if (!alreadyDocumented)
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = IdempotencyHeaders.Key,
                In = ParameterLocation.Header,
                Required = true,
                Description = "Unique client-generated key (1-128 characters) to safely deduplicate retried ingestion requests.",
                Schema = new OpenApiSchema
                {
                    Type = JsonSchemaType.String,
                    MinLength = 1,
                    MaxLength = 128
                }
            });
        }

        return Task.CompletedTask;
    }
}
