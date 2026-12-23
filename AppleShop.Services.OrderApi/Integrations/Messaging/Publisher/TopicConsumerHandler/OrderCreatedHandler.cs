using AppleShop.Services.OrderApi.Integrations.Messaging.Publisher;
using AppleShop.Services.OrderApi.Integrations.Messaging.Queue;
using AppleShop.Services.OrderApi.Models.Entities;
using AppleShop.Services.OrderApi.Models.Messages;
using AppleShop.Services.OrderApi.Repository;
using System.Text.Json;

namespace AppleShop.Services.OrderApi.Integrations.Messaging.Publisher.TopicConsumerHandler
{
    public class OrderCreatedHandler : IOrderCreatedHandler
    {
        //private readonly AppDbContext _db;
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };
        //private readonly IRabbitMQQueuePush _rabbitMQQueue;
        private readonly IRabbitMQPublisher _rabbitMQPublisher;
        private readonly IOrderRepository _orderRepository;
        //private readonly string _queueName;

        public OrderCreatedHandler(IOrderRepository orderRepository
            //, IRabbitMQQueuePush rabbitMQQueue
            , IConfiguration config, IRabbitMQPublisher rabbitMQPublisher)
        {
            //_queueName = config["RabbitMQ:OrderQueue"]!;

            _orderRepository = orderRepository;
            //_rabbitMQQueue = rabbitMQQueue;
            _rabbitMQPublisher = rabbitMQPublisher;
        }

        //public OrderCreatedHandler(AppDbContext db) => _db = db;

        public async Task HandleAsync(string raw, CancellationToken ct)
        {
            var msg = JsonSerializer.Deserialize<CheckoutHeaderDto>(raw, _json);
            if (msg is null) throw new InvalidOperationException("Bad payload");

            OrderHeader orderHeader = new()
            {
                UserId = msg.UserId,
                FirstName = msg.FirstName,
                LastName = msg.LastName,
                OrderDetails = new List<OrderDetails>(),
                CardNumber = msg.CardNumber,
                CouponCode = msg.CouponCode,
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
                await _rabbitMQPublisher.PublishAsync(paymentRequestMessage);
            }
            catch (Exception e)
            {
                throw;
            }

            await Task.CompletedTask;
        }
    }
}