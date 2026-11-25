using AppleShop.Services.OrderApi.Models.Messages;
using AppleShop.Services.OrderApi.Models.Messages;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace AppleShop.Services.OrderApi.Integrations.Messaging.Queue
{
    public class RabbitMQQueuePush : IRabbitMQQueuePush
    {
        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IConnection _connection;
        private readonly IChannel _channel;
        private readonly ILogger<RabbitMQQueuePush> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1); // IChannel is not thread-safe

        public RabbitMQQueuePush(IConfiguration config, ILogger<RabbitMQQueuePush> logger)
        {
            _logger = logger;
            var factory = new ConnectionFactory
            {
                HostName = config["RabbitMQ:HostName"]!,
                UserName = config["RabbitMQ:UserName"]!,
                Password = config["RabbitMQ:Password"]!,
                Port = int.Parse(config["RabbitMQ:Port"]!),
                AutomaticRecoveryEnabled = true
            };

            // One connection + one channel for the lifetime of the app
            _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();

            var opts = new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true);
            _channel = _connection.CreateChannelAsync(opts).GetAwaiter().GetResult();
        }

        // ── Public overload: BaseMessage (JSON) ──
        public Task SendMessageAsync(BaseMessage message, string queueName, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            var body = JsonSerializer.SerializeToUtf8Bytes(message, message.GetType(), _jsonOpts);
            return SendCoreAsync(queueName, body, "application/json", message.MessageId.ToString(), ct);
        }

        // ── Public overload: raw string ──
        public Task SendMessageAsync(string message, string queueName, CancellationToken ct = default) =>
            SendCoreAsync(queueName, Encoding.UTF8.GetBytes(message), "text/plain", Guid.NewGuid().ToString(), ct);

        // ── Shared private core ──
        private async Task SendCoreAsync(string queueName, byte[] body, string contentType, string messageId, CancellationToken ct)
        {
            await _gate.WaitAsync(ct);
            try
            {
                // Declare the quorum queue (idempotent). Doing this on every send is cheap
                // because RabbitMQ caches it, but you can also do it once in the ctor.
                await _channel.QueueDeclareAsync(
                    queue: queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: new Dictionary<string, object?> { { "x-queue-type", "quorum" } },
                    cancellationToken: ct);

                var props = new BasicProperties
                {
                    Persistent = true,
                    DeliveryMode = DeliveryModes.Persistent,
                    ContentType = contentType,
                    MessageId = messageId,
                    Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                };

                // exchange = ""  →  default exchange, routingKey = queueName routes to that queue directly
                await _channel.BasicPublishAsync(
                    exchange: string.Empty,
                    routingKey: queueName,
                    mandatory: true,
                    basicProperties: props,
                    body: body,
                    cancellationToken: ct);

                _logger.LogInformation("Message sent to '{Queue}' (id={MessageId})", queueName, messageId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send message to '{Queue}'", queueName);
                throw;
            }
            finally
            {
                _gate.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _channel.DisposeAsync();
            await _connection.DisposeAsync();
            _gate.Dispose();
        }
    }
}
