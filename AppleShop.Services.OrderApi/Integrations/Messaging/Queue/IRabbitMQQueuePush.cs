using AppleShop.Services.OrderApi.Models.Messages;

namespace AppleShop.Services.OrderApi.Integrations.Messaging.Queue
{
    public interface IRabbitMQQueuePush
    {
        Task SendMessageAsync(BaseMessage message, string queueName, CancellationToken ct = default);
        Task SendMessageAsync(string message, string queueName, CancellationToken ct = default);
    }
}