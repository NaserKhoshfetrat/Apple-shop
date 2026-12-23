using AppleShop.Services.OrderApi.Integrations.Messaging.Publisher.TopicConsumerHandler;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using System.Text;

namespace AppleShop.Services.OrderApi.Integrations.Messaging.Publisher.Subscriber
{
    public class RabbitMqConsumerService_OrderCreated : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RabbitMqConsumerService_OrderCreated> _logger;
        private readonly IConfiguration _config;
        private readonly string _ExchangeName;
        private readonly string _QueueName_Order;
        private readonly string _BindingRoutingKey_orderCreated;

        public RabbitMqConsumerService_OrderCreated(
            IServiceScopeFactory scopeFactory,
            ILogger<RabbitMqConsumerService_OrderCreated> logger,
            IConfiguration config)
        {
            _ExchangeName = config["RabbitMQ:ExchangeName"]!;
            _QueueName_Order = config["RabbitMQ:QueueName_Order"]!;
            _BindingRoutingKey_orderCreated = config["RabbitMQ:BindingRoutingKey_orderCreated"]!;

            _scopeFactory = scopeFactory;
            _logger = logger;
            _config = config;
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

            // idempotent
            await channel.ExchangeDeclareAsync(_ExchangeName, ExchangeType.Topic, durable: true, cancellationToken: stoppingToken);
            await channel.QueueDeclareAsync(_QueueName_Order, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
            await channel.QueueBindAsync(_QueueName_Order, _ExchangeName, _BindingRoutingKey_orderCreated, cancellationToken: stoppingToken);
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (sender, ea) =>
            {
                if (!channel.IsOpen)
                {
                    _logger.LogWarning("Channel closed, skipping message.");
                    return;
                }

                try
                {
                    var message = Encoding.UTF8.GetString(ea.Body.ToArray());
                    _logger.LogInformation("Received: {Message}", message);

                    // create DI scope per message
                    using var scope = _scopeFactory.CreateScope();
                    var handler = scope.ServiceProvider.GetRequiredService<IOrderCreatedHandler>();
                    await handler.HandleAsync(message, stoppingToken);

                    if (channel.IsOpen)
                        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogWarning("Shutdown requested, message will be requeued.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing message.");
                    if (channel.IsOpen)
                    {
                        try { await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true); }
                        catch (AlreadyClosedException) { /* broker auto-requeues */ }
                    }
                }
            };

            await channel.BasicConsumeAsync(_QueueName_Order, autoAck: false, consumer, stoppingToken);

            _logger.LogInformation("Consumer started, waiting for messages...");
            try { await Task.Delay(Timeout.Infinite, stoppingToken); }
            catch (OperationCanceledException) { /* normal shutdown */ }
        }
    }
}