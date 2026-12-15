using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace WebhookRelay.Api.OpenApi;

public sealed class ProblemDetailsOperationTransformer : IOpenApiOperationTransformer
{
    private const string ProblemMediaType = "application/problem+json";

    public async Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var problemSchema = await context.GetOrCreateSchemaAsync(
            typeof(ProblemDetails),
            cancellationToken: cancellationToken);

        operation.Responses ??= [];

        if (operation.Responses.TryGetValue("404", out var existing404) &&
            (existing404.Content is null || existing404.Content.Count == 0))
        {
            operation.Responses["404"] = CreateProblemResponse("Resource not found", problemSchema);
        }

        if (!operation.Responses.ContainsKey("500"))
        {
            operation.Responses["500"] = CreateProblemResponse("Unexpected server error", problemSchema);
        }
    }

    private static OpenApiResponse CreateProblemResponse(string description, IOpenApiSchema schema) =>
        new()
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                [ProblemMediaType] = new OpenApiMediaType
                {
                    Schema = schema
                }
            }
        };
}
