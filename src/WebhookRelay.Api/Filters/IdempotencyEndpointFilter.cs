using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using WebhookRelay.Core.Idempotency;

namespace WebhookRelay.Api.Filters;

public static class IdempotencyHeaders
{
    public const string Key = "Idempotency-Key";
    public const string Replayed = "Idempotency-Replayed";
}

public sealed class RequiresIdempotencyKeyMetadata;

public sealed class IdempotencyEndpointFilter<TRequest>(
    IIdempotencyStore store,
    TimeProvider timeProvider,
    IOptions<JsonOptions> jsonOptions) : IEndpointFilter
    where TRequest : class
{
    private const int MaxKeyLength = 128;

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (!httpContext.Request.Headers.TryGetValue(IdempotencyHeaders.Key, out var headerValues) ||
            headerValues.Count != 1 ||
            string.IsNullOrWhiteSpace(headerValues[0]))
        {
            return MissingOrInvalidKeyProblem();
        }

        var key = headerValues[0]!.Trim();
        if (key.Length > MaxKeyLength)
        {
            return MissingOrInvalidKeyProblem();
        }

        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["body"] = ["Request payload is required."]
            });
        }

        var requestHash = ComputeRequestHash(httpContext.Request, request, jsonOptions.Value.SerializerOptions);
        var acquisition = await store.AcquireAsync(key, requestHash, httpContext.RequestAborted);

        if (acquisition.Status == IdempotencyAcquisitionStatus.PayloadMismatch)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Idempotency key conflict",
                detail: "The supplied Idempotency-Key was already used with a different request payload.");
        }

        if (acquisition.Status == IdempotencyAcquisitionStatus.Replayed &&
            acquisition.ExistingRecord is { } existing)
        {
            httpContext.Response.Headers[IdempotencyHeaders.Replayed] = "true";
            return Results.Text(
                existing.ResponseBodyJson,
                "application/json",
                Encoding.UTF8,
                existing.StatusCode);
        }

        try
        {
            var result = await next(context);
            var inner = UnwrapResult(result);

            if (inner is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 and var statusCode } &&
                inner is IValueHttpResult { Value: not null } valueResult)
            {
                var bodyJson = JsonSerializer.Serialize(
                    valueResult.Value,
                    valueResult.Value.GetType(),
                    jsonOptions.Value.SerializerOptions);

                store.Complete(
                    key,
                    new IdempotencyRecord(key, requestHash, statusCode, bodyJson, timeProvider.GetUtcNow()));
            }
            else
            {
                store.Release(key);
            }

            return result;
        }
        catch
        {
            store.Release(key);
            throw;
        }
    }

    private static IResult MissingOrInvalidKeyProblem() =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]>
        {
            [IdempotencyHeaders.Key] = [$"A valid {IdempotencyHeaders.Key} header (1-{MaxKeyLength} characters) is required."]
        });

    private static string ComputeRequestHash(
        HttpRequest httpRequest,
        TRequest payload,
        JsonSerializerOptions serializerOptions)
    {
        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hasher.AppendData(Encoding.UTF8.GetBytes($"{httpRequest.Method}:{httpRequest.Path}:"));
        hasher.AppendData(JsonSerializer.SerializeToUtf8Bytes(payload, serializerOptions));
        return Convert.ToHexStringLower(hasher.GetHashAndReset());
    }

    private static object? UnwrapResult(object? result)
    {
        while (result is INestedHttpResult nested)
        {
            result = nested.Result;
        }

        return result;
    }
}

public static class IdempotencyEndpointFilterExtensions
{
    public static RouteHandlerBuilder WithIdempotencyKey<TRequest>(this RouteHandlerBuilder builder)
        where TRequest : class =>
        builder
            .WithMetadata(new RequiresIdempotencyKeyMetadata())
            .AddEndpointFilter<IdempotencyEndpointFilter<TRequest>>()
            .ProducesProblem(StatusCodes.Status409Conflict);
}
