using AppleShop.Services.ShoppingCartApi.Models.Messages;

namespace AppleShop.Services.ShoppingCartApi.Integrations.Messaging.Queue
{
    public interface IRabbitMQQueuePush
    {
        Task SendMessageAsync(BaseMessage message, string queueName, CancellationToken ct = default);
        Task SendMessageAsync(string message, string queueName, CancellationToken ct = default);
    }
}
