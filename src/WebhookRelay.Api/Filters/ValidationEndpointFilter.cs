using WebhookRelay.Core.Validation;

namespace WebhookRelay.Api.Filters;

public sealed class ValidationEndpointFilter<TRequest>(IRequestValidator<TRequest> validator)
    : IEndpointFilter
    where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["body"] = ["Request payload is required."]
            });
        }

        var errors = validator.Validate(request);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }
}

public static class ValidationEndpointFilterExtensions
{
    public static RouteHandlerBuilder WithRequestValidation<TRequest>(this RouteHandlerBuilder builder)
        where TRequest : class =>
        builder
            .AddEndpointFilter<ValidationEndpointFilter<TRequest>>()
            .ProducesValidationProblem();
}
