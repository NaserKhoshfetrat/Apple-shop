using AppleShop.Services.ShoppingCartApi.Models.Messages;

namespace AppleShop.Services.ShoppingCartApi.Integrations.Messaging.Publisher
{
    public interface IRabbitMqPublisher
    {
        Task PublishAsync(string message, CancellationToken ct = default);
        Task PublishAsync(BaseMessage message, CancellationToken ct = default);
    }
}