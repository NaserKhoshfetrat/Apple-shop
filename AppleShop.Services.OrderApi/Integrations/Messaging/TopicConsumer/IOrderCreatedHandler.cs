namespace AppleShop.Services.OrderApi.Integrations.Messaging.Consumer
{
    public interface IOrderCreatedHandler { Task HandleAsync(string raw, CancellationToken ct); }
}