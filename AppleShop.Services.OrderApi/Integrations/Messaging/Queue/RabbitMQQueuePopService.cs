using AppleShop.Services.OrderApi.Integrations.Messaging.Queue.QueueConsumerHandler;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using System.Text;

namespace AppleShop.Services.OrderApi.Integrations.Messaging.Queue
{
    public class RabbitMQQueuePopService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RabbitMQQueuePopService> _logger;
        private readonly IConfiguration _config;
        private readonly string _queueName;

        public RabbitMQQueuePopService(
            IServiceScopeFactory scopeFactory,
            ILogger<RabbitMQQueuePopService> logger,
            IConfiguration config)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _config = config;
            _queueName = config["RabbitMQ:OrderQueue"]!;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {

            var factory = new ConnectionFactory
            {
                HostName = _config["RabbitMQ:HostName"]!,
                UserName = _config["RabbitMQ:UserName"]!,
                Password = _config["RabbitMQ:Password"]!,
                Port = int.Parse(_config["RabbitMQ:Port"]!),
                AutomaticRecoveryEnabled = true
            };

            await using var connection = await factory.CreateConnectionAsync(stoppingToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await channel.QueueDeclareAsync(
                queue: _queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?> { { "x-queue-type", "quorum" } },
                cancellationToken: stoppingToken);

            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, ea) =>
            {
                if (!channel.IsOpen) return;

                try
                {
                    var raw = Encoding.UTF8.GetString(ea.Body.ToArray());
                    _logger.LogInformation("Received from '{Queue}': {Raw}", _queueName, raw);

                    // ⬇ per-message DI scope → scoped services (DbContext, etc.) work
                    using var scope = _scopeFactory.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<IOrderQueuedHandler>();
                    await handler.HandleAsync(raw, stoppingToken);

                    if (channel.IsOpen)
                        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogWarning("Shutdown requested; message will be requeued.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Processing failed; requeueing.");
                    if (channel.IsOpen)
                    {
                        try { await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true); }
                        catch (AlreadyClosedException) { /* broker auto-requeues */ }
                    }
                }
            };

            await channel.BasicConsumeAsync(queue: _queueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
            _logger.LogInformation("Consumer started on '{Queue}'.", _queueName);

            try { await Task.Delay(Timeout.Infinite, stoppingToken); }
            catch (OperationCanceledException) { /* normal shutdown */ }
        }
    }

}