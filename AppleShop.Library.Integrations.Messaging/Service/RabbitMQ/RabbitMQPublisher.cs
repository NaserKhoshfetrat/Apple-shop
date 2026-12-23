using AppleShop.Library.Integrations.Messaging.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace AppleShop.Library.Integrations.Messaging.Service.RabbitMQ
{
    public class RabbitMQPublisher : IRabbitMQPublisher
    {
        private readonly RabbitMQSettings _settings;
        private readonly ILogger<RabbitMQPublisher> _logger;

        public RabbitMQPublisher(IOptions<RabbitMQSettings> settings, ILogger<RabbitMQPublisher> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public Task PublishAsync(string message, string? routingKey = null, CancellationToken cancellationToken = default)
            => PublishRawAsync(Encoding.UTF8.GetBytes(message), routingKey, contentType: "text/plain", cancellationToken);

        public Task PublishJsonAsync<T>(T payload, string? routingKey = null, CancellationToken cancellationToken = default)
            => PublishRawAsync(
                JsonSerializer.SerializeToUtf8Bytes(payload),
                routingKey,
                contentType: "application/json",
                cancellationToken);

        private async Task PublishRawAsync(byte[] body, string? routingKey, string contentType, CancellationToken cancellationToken)
        {
            routingKey ??= _settings.DefaultPublishRoutingKey;

            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                UserName = _settings.UserName,
                Password = _settings.Password,
                Port = _settings.Port,
                AutomaticRecoveryEnabled = true
            };

            await using var connection = await factory.CreateConnectionAsync(cancellationToken);

            // publisherConfirmationsEnabled + tracking => BasicPublishAsync throws on NACK / return
            var channelOpts = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);

            await using var channel = await connection.CreateChannelAsync(channelOpts, cancellationToken);

            // Only the exchange is the publisher's concern. Queue + binding belong to the consumer.
            await channel.ExchangeDeclareAsync(
                exchange: _settings.ExchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            var props = new BasicProperties
            {
                Persistent = true,
                ContentType = contentType,
                DeliveryMode = DeliveryModes.Persistent
            };

            try
            {
                await channel.BasicPublishAsync(
                    exchange: _settings.ExchangeName,
                    routingKey: routingKey,
                    mandatory: true,              // unroutable => exception
                    basicProperties: props,
                    body: body,
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish message with routing key {RoutingKey}", routingKey);
                throw new InvalidOperationException(
                    $"Failed to publish message to RabbitMQ with routing key '{routingKey}'.", ex);
            }
        }
    }
}

//namespace AppleShop.Integrations.Messaging.Service.RabbitMQ
//{
//    public class RabbitMQPublisher : IRabbitMQPublisher
//    {
//        private readonly RabbitMQSettings _settings;
//        private readonly ILogger<RabbitMQPublisher> _logger;

//        public RabbitMQPublisher(IOptions<RabbitMQSettings> settings, ILogger<RabbitMQPublisher> logger)
//        {
//            _settings = settings.Value;
//            _logger = logger;
//        }

//        public async Task PublishAsync(string message, string? routingKey = null, CancellationToken cancellationToken = default)
//        {
//            routingKey ??= _settings.DefaultPublishRoutingKey;

//            var factory = new ConnectionFactory {
//                HostName = _settings.HostName,
//                UserName = _settings.UserName,
//                Password = _settings.Password,
//                Port = _settings.Port,
//                AutomaticRecoveryEnabled = true
//            };

//            await using var connection = await factory.CreateConnectionAsync(cancellationToken);
//            var channelOpts = new CreateChannelOptions(true, true);
//            await using var channel = await connection.CreateChannelAsync(channelOpts, cancellationToken);

//            await channel.ExchangeDeclareAsync(_settings.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);
//            await channel.QueueDeclareAsync(_settings.QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
//            await channel.QueueBindAsync(_settings.QueueName, _settings.ExchangeName, _settings.BindingRoutingKey, cancellationToken: cancellationToken);

//            var body = Encoding.UTF8.GetBytes(message);
//            var props = new BasicProperties
//            {
//                Persistent = true,
//                ContentType = "text/plain",
//                DeliveryMode = DeliveryModes.Persistent
//            };

//            try
//            {
//                await channel.BasicPublishAsync(
//                    exchange: _settings.ExchangeName,
//                    routingKey: routingKey,
//                    mandatory: true,
//                    basicProperties: props,
//                    body: body,
//                    cancellationToken: cancellationToken);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Failed to publish message with routing key {RoutingKey}", routingKey);
//                throw new InvalidOperationException($"Failed to publish message to RabbitMQ with routing key {_settings.DefaultPublishRoutingKey}.", ex);
//            }
//        }
//    }
//}