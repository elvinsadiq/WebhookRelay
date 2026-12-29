using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using WebhookRelay.Core.Configuration;

namespace WebhookRelay.Api.OpenApi;

public static class OpenApiExtensions
{
    public static IServiceCollection AddRelayOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer<V1DocumentInfoTransformer>();
            options.AddOperationTransformer<ProblemDetailsOperationTransformer>();
            options.AddOperationTransformer<IdempotencyHeaderOperationTransformer>();
        });

        return services;
    }

    public static WebApplication MapRelayOpenApi(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<RelayOptions>>().Value;
        if (!options.EnableApiDocs)
        {
            return app;
        }

        app.MapOpenApi("/openapi/{documentName}.json");
        app.MapScalarApiReference("/scalar", scalar =>
        {
            scalar
                .WithTitle($"{options.ServiceName} API Reference")
                .WithOpenApiRoutePattern("/openapi/{documentName}.json");
        });

        return app;
    }
}
