namespace AppleShop.Services.OrderApi.Integrations.Messaging.Publisher.TopicConsumerHandler
{
    public interface IOrderCreatedHandler { Task HandleAsync(string raw, CancellationToken ct); }
}