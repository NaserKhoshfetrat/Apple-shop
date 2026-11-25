using AppleShop.Services.OrderApi.Models.Messages;

namespace AppleShop.Services.OrderApi.Integrations.Messaging.Publisher
{
    public interface IRabbitMQPublisher
    {
        Task PublishAsync(string message, CancellationToken ct = default);
        Task PublishAsync(BaseMessage message, CancellationToken ct = default);
    }
}