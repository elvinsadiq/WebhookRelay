namespace WebhookRelay.Api.Endpoints;

public interface IEndpointGroup
{
    void Map(IEndpointRouteBuilder app);
}
