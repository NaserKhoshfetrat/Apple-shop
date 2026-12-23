using AppleShop.Library.Integrations.Messaging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json.Serialization;

namespace AppleShop.Library.Integrations.Messaging.Handler.Example
{
    public sealed class OrderCreatedEvent
    {
        [JsonPropertyName("orderId")]
        public Guid OrderId { get; set; }

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }
    }

    public class OrderCreatedHandler : IMessageHandler<OrderCreatedEvent>
    {
        //todo: register in DI container:
        //builder.Services.AddMessageHandler<OrderCreatedHandler, OrderCreatedEvent>();

        public string QueueName => "orders_queue";

        private readonly ILogger<OrderCreatedHandler> _logger;
        private readonly IServiceScopeFactory _serviceScopeFactory;

        public OrderCreatedHandler(
            IServiceScopeFactory serviceScopeFactory,
            ILogger<OrderCreatedHandler> logger)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }

        public async Task HandleAsync(OrderCreatedEvent message, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Order {OrderId} created, amount {Amount}", message.OrderId, message.Amount);
        }
    }
}