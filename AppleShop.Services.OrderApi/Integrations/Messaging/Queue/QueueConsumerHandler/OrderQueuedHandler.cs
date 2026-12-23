using AppleShop.Services.OrderApi.Integrations.Messaging.Publisher;
using AppleShop.Services.OrderApi.Integrations.Messaging.Queue;
using AppleShop.Services.OrderApi.Models.Entities;
using AppleShop.Services.OrderApi.Models.Messages;
using AppleShop.Services.OrderApi.Repository;
using System.Text.Json;

namespace AppleShop.Services.OrderApi.Integrations.Messaging.Queue.QueueConsumerHandler
{
    public class OrderQueuedHandler : IOrderQueuedHandler
    {
        private static readonly System.Text.Json.JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };
        private readonly ILogger<OrderQueuedHandler> _logger;
        private readonly IRabbitMQPublisher _rabbitMQPublisher;
        private readonly IRabbitMQQueuePush _rabbitMQQueue;
        private readonly IOrderRepository _orderRepository;
        private readonly string _orderQueue;
        private readonly bool _usePubSubInsteadOfQueue = true;

        public OrderQueuedHandler(IConfiguration configuration, IOrderRepository orderRepository, IRabbitMQQueuePush rabbitMQQueue, ILogger<OrderQueuedHandler> logger, IRabbitMQPublisher rabbitMQPublisher)
        {
            _orderRepository = orderRepository;
            _rabbitMQQueue = rabbitMQQueue;
            _logger = logger;
            _rabbitMQPublisher = rabbitMQPublisher;
            _orderQueue = configuration["RabbitMQ:QueueName_Order"]!;
        }

        public async Task HandleAsync(string raw, CancellationToken ct)
        {
            try
            {
                var msg = JsonSerializer.Deserialize<CheckoutHeaderDto>(raw, _json)
                    ?? throw new InvalidOperationException("Bad payload");

                OrderHeader orderHeader = new()
                {
                    UserId = msg.UserId,
                    FirstName = msg.FirstName,
                    LastName = msg.LastName,
                    OrderDetails = new List<OrderDetails>(),
                    CardNumber = msg.CardNumber,
                    CouponCode = msg.CouponCode ?? string.Empty,
                    CVV = msg.CVV,
                    DiscountTotal = msg.DiscountTotal,
                    Email = msg.Email,
                    ExpiryMonthYear = msg.ExpiryMonthYear,
                    OrderTotal = msg.OrderTotal,
                    Phone = msg.Phone,
                    PickupDateTime = msg.PickupDateTime,

                    OrderTime = DateTime.UtcNow,
                    PaymentStatus = false
                };

                if (msg.ShoppingCartDetails is not null)
                {
                    foreach (var detailList in msg.ShoppingCartDetails)
                    {
                        OrderDetails orderDetails = new()
                        {
                            ProductId = detailList.ProductId,
                            ProductName = detailList.Product.Name,
                            Price = detailList.Product.Price,
                            Count = detailList.Count
                        };
                        orderHeader.CartTotalItems += detailList.Count;
                        orderHeader.OrderDetails.Add(orderDetails);
                    }
                }

                await _orderRepository.AddOrder(orderHeader);

                PaymentRequestMessage paymentRequestMessage = new()
                {
                    Name = orderHeader.FirstName + " " + orderHeader.LastName,
                    CardNumber = orderHeader.CardNumber,
                    CVV = orderHeader.CVV,
                    ExpiryMonthYear = orderHeader.ExpiryMonthYear,
                    OrderId = orderHeader.OrderHeaderId,
                    OrderTotal = orderHeader.OrderTotal,
                    Email = orderHeader.Email
                };

                try
                {
                    if (_usePubSubInsteadOfQueue)
                    {
                        await _rabbitMQPublisher.PublishAsync(paymentRequestMessage);
                    }
                    else
                    {
                        await _rabbitMQQueue.SendMessageAsync(paymentRequestMessage, _orderQueue);
                    }
                }
                catch (Exception e)
                {
                    throw;
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}