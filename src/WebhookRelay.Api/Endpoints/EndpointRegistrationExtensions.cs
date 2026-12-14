using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebhookRelay.Api.Endpoints;

public static class EndpointRegistrationExtensions
{
    public static IServiceCollection AddEndpointGroup<TGroup>(this IServiceCollection services)
        where TGroup : class, IEndpointGroup
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEndpointGroup, TGroup>());
        return services;
    }

    public static WebApplication MapEndpointGroups(this WebApplication app)
    {
        foreach (var group in app.Services.GetServices<IEndpointGroup>())
        {
            group.Map(app);
        }

        return app;
    }
}
