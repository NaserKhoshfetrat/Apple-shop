using AppleShop.Library.Integrations.Messaging.Abstractions;
using AppleShop.Library.Integrations.Messaging.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace AppleShop.Library.Integrations.Messaging.Service.RabbitMQ
{
    public class RabbitMQConsumerService : BackgroundService
    {
        private readonly RabbitMQSettings _settings;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RabbitMQConsumerService> _logger;

        private readonly Dictionary<string, List<HandlerRegistration>> _handlersByQueue;
        private readonly JsonSerializerOptions _jsonOptions;

        private IConnection? _connection;
        private IChannel? _channel;

        private sealed record HandlerRegistration(
            Type MessageType,
            MethodInfo HandleMethod);

        public RabbitMQConsumerService(
            IOptions<RabbitMQSettings> settings,
            IEnumerable<IMessageHandler> handlers,   // every registered handler, all TMessage
            IServiceScopeFactory scopeFactory,
            ILogger<RabbitMQConsumerService> logger)
        {
            _settings = settings.Value;
            _scopeFactory = scopeFactory;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            _handlersByQueue = new Dictionary<string, List<HandlerRegistration>>();

            foreach (var handler in handlers)
            {
                var handlerType = handler.GetType();
                var messageType = handlerType
                    .GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMessageHandler<>))
                    .Select(i => i.GetGenericArguments()[0])
                    .FirstOrDefault();

                if (messageType is null)
                {
                    _logger.LogWarning("Handler {Handler} does not implement IMessageHandler<TMessage>", handlerType.Name);
                    continue;
                }

                var handleMethod = typeof(IMessageHandler<>)
                    .MakeGenericType(messageType)
                    .GetMethod(nameof(IMessageHandler<object>.HandleAsync))!;

                if (!_handlersByQueue.TryGetValue(handler.QueueName, out var list))
                {
                    list = new List<HandlerRegistration>();
                    _handlersByQueue[handler.QueueName] = list;
                }

                list.Add(new HandlerRegistration(messageType, handleMethod));
                _logger.LogInformation("Registered handler {Handler} for queue {Queue} with message type {MessageType}",
                    handlerType.Name, handler.QueueName, messageType.Name);
            }
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                UserName = _settings.UserName,
                Password = _settings.Password,
                Port = _settings.Port,
                AutomaticRecoveryEnabled = true
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await base.StartAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_channel is null) return;

            foreach (var (queueName, registrations) in _handlersByQueue)
            {
                if (!_settings.Queues.TryGetValue(queueName, out var queueSettings))
                {
                    _logger.LogError("No RabbitMQ queue settings found for queue {Queue}. Skipping.", queueName);
                    continue;
                }

                await _channel.ExchangeDeclareAsync(_settings.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
                await _channel.QueueDeclareAsync(queueSettings.QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
                await _channel.QueueBindAsync(queueSettings.QueueName, _settings.ExchangeName, queueSettings.BindingRoutingKey, cancellationToken: stoppingToken);

                await _channel.BasicQosAsync(0, queueSettings.PrefetchCount, global: false, cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.ReceivedAsync += (_, ea) => DispatchAsync(ea, registrations, stoppingToken);

                await _channel.BasicConsumeAsync(queueSettings.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

                _logger.LogInformation("Consuming from queue {Queue} ({Count} handler(s))", queueSettings.QueueName, registrations.Count);
            }

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        private async Task DispatchAsync(
            BasicDeliverEventArgs ea,
            List<HandlerRegistration> registrations,
            CancellationToken stoppingToken)
        {
            if (_channel is null || _channel.IsClosed) return;

            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());

                await using var scope = _scopeFactory.CreateAsyncScope();

                foreach (var reg in registrations)
                {
                    // Resolve every IMessageHandler<TMessage> for this message type
                    var typedHandlerInterface = typeof(IMessageHandler<>).MakeGenericType(reg.MessageType);
                    var handlers = scope.ServiceProvider.GetServices(typedHandlerInterface);

                    var message = JsonSerializer.Deserialize(json, reg.MessageType, _jsonOptions);

                    foreach (var handler in handlers)
                    {
                        if (handler is null) continue;
                        await (Task)reg.HandleMethod.Invoke(handler, new[] { message, stoppingToken })!;
                    }
                }

                if (_channel.IsOpen)
                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Shutdown — leave unacked, channel close requeues
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message on delivery tag {DeliveryTag}", ea.DeliveryTag);
                if (_channel.IsOpen)
                {
                    try
                    {
                        await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                    }
                    catch (AlreadyClosedException) { /* channel died, RabbitMQ requeues */ }
                }
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _channel?.Dispose();
            _connection?.Dispose();
            await base.StopAsync(cancellationToken);
        }
        /*using AppleShop.Integrations.Messaging.Abstractions;
using System.Text.Json.Serialization;

public sealed class OrderCreatedEvent
{
    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }
}

public class OrderCreatedHandler : IMessageHandler<OrderCreatedEvent>
{
    public string QueueName => "orders_queue";

    private readonly AppDbContext _db;
    private readonly ILogger<OrderCreatedHandler> _logger;

    public OrderCreatedHandler(AppDbContext db, ILogger<OrderCreatedHandler> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task HandleAsync(OrderCreatedEvent message, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Order {OrderId} created, amount {Amount}", message.OrderId, message.Amount);
        // ... persist, etc. _db is scoped to this message thanks to IServiceScopeFactory
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public class AuditHandler : IMessageHandler<string>
{
    public string QueueName => "audit_queue";

    private readonly ILogger<AuditHandler> _logger;
    public AuditHandler(ILogger<AuditHandler> logger) => _logger = logger;

    public Task HandleAsync(string message, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Audit: {Message}", message);
        return Task.CompletedTask;
    }
}*/
    }

    //public class RabbitMQConsumerService : BackgroundService
    //{
    //    private readonly RabbitMQSettings _settings;
    //    private readonly ILogger<RabbitMQConsumerService> _logger;
    //    private readonly IServiceScopeFactory _scopeFactory;
    //    private IConnection? _connection;
    //    private IChannel? _channel;

    //    public RabbitMQConsumerService(IOptions<RabbitMQSettings> settings, IServiceScopeFactory scopeFactory, ILogger<RabbitMQConsumerService> logger)
    //    {
    //        _settings = settings.Value;
    //        _scopeFactory = scopeFactory;
    //        _logger = logger;
    //    }

    //    public override async Task StartAsync(CancellationToken cancellationToken)
    //    {
    //        // Initialize connection in StartAsync to fail fast if RabbitMQ is down, 
    //        // or do it in ExecuteAsync if you want the API to start regardless.
    //        var factory = new ConnectionFactory
    //        {
    //            HostName = _settings.HostName,
    //            UserName = _settings.UserName,
    //            Password = _settings.Password,
    //            Port = _settings.Port,
    //            AutomaticRecoveryEnabled = true
    //        };

    //        _connection = await factory.CreateConnectionAsync(cancellationToken);
    //        _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

    //        await base.StartAsync(cancellationToken);
    //    }

    //    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    //    {
    //        if (_channel is null) return;

    //        // Declare topology (Idempotent)
    //        await _channel.ExchangeDeclareAsync(_settings.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
    //        await _channel.QueueDeclareAsync(_settings.QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
    //        await _channel.QueueBindAsync(_settings.QueueName, _settings.ExchangeName, _settings.BindingRoutingKey, cancellationToken: stoppingToken);

    //        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

    //        var consumer = new AsyncEventingBasicConsumer(_channel);
    //        consumer.ReceivedAsync += async (sender, ea) =>
    //        {
    //            if (_channel.IsClosed) return;

    //            try
    //            {
    //                var body = ea.Body.ToArray();
    //                var message = Encoding.UTF8.GetString(body);
    //                _logger.LogInformation("Received: {Message}", message);

    //                // delegate to the injected handler
    //                await using var scope = _scopeFactory.CreateAsyncScope();
    //                var handler = scope.ServiceProvider.GetRequiredService<IMessageHandler>();
    //                await handler.HandleAsync(message, stoppingToken);

    //                if (_channel.IsOpen)
    //                {
    //                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
    //                }
    //            }
    //            catch (OperationCanceledException)
    //            {
    //                // App shutting down; do not nack, let channel close requeue it.
    //            }
    //            catch (Exception ex)
    //            {
    //                _logger.LogError(ex, "Error processing message");
    //                if (_channel.IsOpen)
    //                {
    //                    try { await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken); }
    //                    catch (AlreadyClosedException) { /* Channel died, RabbitMQ will requeue */ }
    //                }
    //            }
    //        };

    //        await _channel.BasicConsumeAsync(_settings.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

    //        // Keep the service alive until the application stops
    //        await Task.Delay(Timeout.Infinite, stoppingToken);
    //    }

    //    public override async Task StopAsync(CancellationToken cancellationToken)
    //    {
    //        _channel?.Dispose();
    //        _connection?.Dispose();
    //        await base.StopAsync(cancellationToken);
    //    }
    /* //public class OrderCreatedMessageHandler : IMessageHandler
    //{
    //    private readonly IOrderRepository _orders;
    //    private readonly ILogger<OrderCreatedMessageHandler> _logger;

    //    public OrderCreatedMessageHandler(IOrderRepository orders, ILogger<OrderCreatedMessageHandler> logger)
    //    {
    //        _orders = orders;
    //        _logger = logger;
    //    }

    //    public async Task HandleAsync(string message, CancellationToken cancellationToken)
    //    {
    //        // real business logic — parse JSON, save to DB, call services, etc.
    //        _logger.LogInformation("Processing order event: {Message}", message);
    //        await Task.CompletedTask;
    //    }
    //} */
    //}


}