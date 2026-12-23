using AppleShop.Services.Email.Models.Messages;
using AppleShop.Services.Email.Repository;
using System.Text.Json;

namespace AppleShop.Services.Email.Integrations.Messaging.Publisher.TopicConsumer
{
    public class OrderEmailHandler : IOrderCreatedHandler
    {
        private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };
        private readonly IRabbitMQPublisher _rabbitMQPublisher;
        private readonly IEmailRepository _emailRepository;
        //private readonly AppDbContext _db;
        //public OrderCreatedHandler(AppDbContext db) => _db = db;

        public OrderEmailHandler(IEmailRepository emailRepository, IConfiguration config, IRabbitMQPublisher rabbitMQPublisher)
        {
            _emailRepository = emailRepository;
            _rabbitMQPublisher = rabbitMQPublisher;
        }

        public async Task HandleAsync(string raw, CancellationToken ct)
        {
            UpdatePaymentResultMessage? msg = JsonSerializer.Deserialize<UpdatePaymentResultMessage>(raw, _json);
            if (msg is null) throw new InvalidOperationException("Bad payload");

            try
            {
                await _emailRepository.SendAndLogEmail(msg!);
            }
            catch (Exception e)
            {
                throw;
            }

            await Task.CompletedTask;
        }
    }
}