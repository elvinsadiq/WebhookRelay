using System.Diagnostics;
using Microsoft.Extensions.Options;
using WebhookRelay.Api.Delivery;
using WebhookRelay.Api.Endpoints;
using WebhookRelay.Api.Middleware;
using WebhookRelay.Api.OpenApi;
using WebhookRelay.Api.Validation;
using WebhookRelay.Core.Configuration;
using WebhookRelay.Core.Deliveries;
using WebhookRelay.Core.Idempotency;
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
builder.Services.AddSingleton<IDeliveryStore, InMemoryDeliveryStore>();
builder.Services.AddSingleton<IDeliveryQueue>(sp =>
    new BoundedDeliveryQueue(sp.GetRequiredService<IOptions<RelayOptions>>().Value.QueueCapacity));
builder.Services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
builder.Services.AddSingleton<IWebhookSigner, HmacSha256WebhookSigner>();
builder.Services.AddSingleton<IRetryBackoffPolicy>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<RelayOptions>>().Value;
    return new JitteredExponentialBackoffPolicy(
        TimeSpan.FromMilliseconds(opts.BaseRetryDelayMs),
        TimeSpan.FromMilliseconds(opts.MaxRetryDelayMs));
});
builder.Services.AddHttpClient<IWebhookSender, HttpWebhookSender>();
builder.Services.AddHostedService<DeliveryWorkerService>();
builder.Services.AddSingleton<IRequestValidator<CreateSubscriptionRequest>, CreateSubscriptionRequestValidator>();
builder.Services.AddSingleton<IRequestValidator<IngestEventRequest>, IngestEventRequestValidator>();
builder.Services.AddRelayOpenApi();
builder.Services.AddEndpointGroup<HealthEndpoints>();
builder.Services.AddEndpointGroup<SubscriptionEndpoints>();
builder.Services.AddEndpointGroup<EventEndpoints>();
builder.Services.AddEndpointGroup<DeliveryEndpoints>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapRelayOpenApi();
app.MapEndpointGroups();

app.Run();

public partial class Program;
