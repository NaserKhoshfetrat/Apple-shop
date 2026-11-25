using AppleShop.Integrations.Messaging.Models;

namespace AppleShop.Integrations.Messaging.Service.RabbitMQ
{
    public interface IRabbitMQPublisher
    {
        public interface IRabbitMQPublisher
        {
            /// <summary>Publish a raw string payload (UTF-8, text/plain).</summary>
            Task PublishAsync(string message, string? routingKey = null, CancellationToken cancellationToken = default);

            /// <summary>Publish a typed payload serialized as JSON.</summary>
            Task PublishJsonAsync<T>(T payload, string? routingKey = null, CancellationToken cancellationToken = default);
        }
    }
}