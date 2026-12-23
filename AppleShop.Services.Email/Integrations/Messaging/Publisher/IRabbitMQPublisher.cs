using AppleShop.Services.Email.Models.Messages;

namespace AppleShop.Services.Email.Integrations.Messaging.Publisher
{
    public interface IRabbitMQPublisher
    {
        Task PublishAsync(string message, CancellationToken ct = default);
        Task PublishAsync(BaseMessage message, CancellationToken ct = default);
    }
}