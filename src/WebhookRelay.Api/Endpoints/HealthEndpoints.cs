using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using WebhookRelay.Core.Configuration;

namespace WebhookRelay.Api.Endpoints;

public sealed class HealthEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/healthz", GetHealth)
            .WithName("GetHealth")
            .WithTags("Health")
            .WithSummary("Check service liveness")
            .WithDescription("Returns service health status and current UTC server timestamp.");
    }

    private static Ok<HealthStatusResponse> GetHealth(
        IOptions<RelayOptions> options,
        TimeProvider timeProvider) =>
        TypedResults.Ok(new HealthStatusResponse(
            options.Value.ServiceName,
            "healthy",
            timeProvider.GetUtcNow()));
}

public sealed record HealthStatusResponse(
    string Service,
    string Status,
    DateTimeOffset TimestampUtc);
