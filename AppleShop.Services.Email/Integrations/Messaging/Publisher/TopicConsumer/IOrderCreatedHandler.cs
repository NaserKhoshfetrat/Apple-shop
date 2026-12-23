namespace AppleShop.Services.Email.Integrations.Messaging.Publisher.TopicConsumer
{
    public interface IOrderCreatedHandler { Task HandleAsync(string raw, CancellationToken ct); }
}