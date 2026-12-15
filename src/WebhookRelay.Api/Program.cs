using System.Diagnostics;
using WebhookRelay.Api.Endpoints;
using WebhookRelay.Api.Middleware;
using WebhookRelay.Api.OpenApi;
using WebhookRelay.Api.Validation;
using WebhookRelay.Core.Configuration;
using WebhookRelay.Core.Subscriptions;
using WebhookRelay.Core.Validation;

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

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance =
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddSingleton<ISubscriptionStore, InMemorySubscriptionStore>();
builder.Services.AddSingleton<IRequestValidator<CreateSubscriptionRequest>, CreateSubscriptionRequestValidator>();
builder.Services.AddRelayOpenApi();
builder.Services.AddEndpointGroup<HealthEndpoints>();
builder.Services.AddEndpointGroup<SubscriptionEndpoints>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapRelayOpenApi();
app.MapEndpointGroups();

app.Run();

public partial class Program;
