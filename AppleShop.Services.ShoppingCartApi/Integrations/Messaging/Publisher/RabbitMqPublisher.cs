using AppleShop.Services.ShoppingCartApi.Models.Messages;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace AppleShop.Services.ShoppingCartApi.Integrations.Messaging.Publisher
{
    public class RabbitMqPublisher : IRabbitMqPublisher, IAsyncDisposable
    {
        private readonly string _ExchangeName;
        private readonly string _QueueName;
        private readonly string _BindingRoutingKey;
        private readonly string _PublishRoutingKey;
        private readonly IConnection _connection;
        private readonly IChannel _channel;
        private readonly ILogger<RabbitMqPublisher> _logger;
        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public RabbitMqPublisher(IConfiguration config, ILogger<RabbitMqPublisher> logger)
        {
            _logger = logger;
            _ExchangeName = config["RabbitMQ:ExchangeName"]!;
            _QueueName = config["RabbitMQ:QueueName"]!;
            _BindingRoutingKey = config["RabbitMQ:BindingRoutingKey"]!;
            _PublishRoutingKey = config["RabbitMQ:PublishRoutingKey"]!;

            var factory = new ConnectionFactory
            {
                HostName = config["RabbitMQ:HostName"]!,
                UserName = config["RabbitMQ:UserName"]!,
                Password = config["RabbitMQ:Password"]!,
                Port = int.Parse(config["RabbitMQ:Port"]!),
                AutomaticRecoveryEnabled = true
            };

            // Create connection and channel only once during startup
            _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();

            // Enable publisher confirms
            var channelOpts = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true
            );
            _channel = _connection.CreateChannelAsync(channelOpts).GetAwaiter().GetResult();

            // Declare exchange/queue (idempotent operation, safe to execute on startup)
            _channel.ExchangeDeclareAsync(_ExchangeName, ExchangeType.Topic, durable: true).GetAwaiter().GetResult();
            _channel.QueueDeclareAsync(_QueueName, durable: true, exclusive: false, autoDelete: false).GetAwaiter().GetResult();
            _channel.QueueBindAsync(_QueueName, _ExchangeName, _BindingRoutingKey).GetAwaiter().GetResult();
        }

        public Task PublishAsync(string message, CancellationToken ct = default) =>
            PublishCoreAsync(
                body: Encoding.UTF8.GetBytes(message),
                contentType: "text/plain",
                messageId: Guid.NewGuid().ToString(),
                messageType: "text",
                logDescription: message,
                ct: ct);

        public Task PublishAsync(BaseMessage message, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            var body = JsonSerializer.SerializeToUtf8Bytes(message, message.GetType(), _jsonOpts);
            return PublishCoreAsync(
                body: body,
                contentType: System.Net.Mime.MediaTypeNames.Application.Json,
                messageId: message.MessageId.ToString(),
                messageType: message.MessageType,
                logDescription: $"{message.MessageType} (id={message.MessageId})",
                ct: ct);
        }

        private async Task PublishCoreAsync(
           byte[] body,
           string contentType,
           string messageId,
           string messageType,
           string logDescription,
           CancellationToken ct)
        {
            var props = new BasicProperties
            {
                Persistent = true,
                ContentType = contentType,
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = messageId,
                Type = messageType,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            try
            {
                await _channel.BasicPublishAsync(
                    exchange: _ExchangeName,
                    routingKey: _PublishRoutingKey,
                    mandatory: true,
                    basicProperties: props,
                    body: body,
                    cancellationToken: ct);

                _logger.LogInformation("Message published & confirmed: {Description}", logDescription);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish message: {Description}", logDescription);
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _channel.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}