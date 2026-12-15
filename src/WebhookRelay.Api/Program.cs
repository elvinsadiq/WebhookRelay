using WebhookRelay.Api.Endpoints;
using WebhookRelay.Api.OpenApi;
using WebhookRelay.Core.Configuration;
using WebhookRelay.Core.Subscriptions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<HostOptions>(options =>
{
    options.ShutdownTimeout = TimeSpan.FromSeconds(15);
});

builder.Services
    .AddOptions<RelayOptions>()
    .BindConfiguration(RelayOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<ISubscriptionStore, InMemorySubscriptionStore>();
builder.Services.AddRelayOpenApi();
builder.Services.AddEndpointGroup<HealthEndpoints>();
builder.Services.AddEndpointGroup<SubscriptionEndpoints>();

var app = builder.Build();

app.MapRelayOpenApi();
app.MapEndpointGroups();

app.Run();

public partial class Program;
