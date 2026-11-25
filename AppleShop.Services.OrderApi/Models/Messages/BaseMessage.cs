namespace AppleShop.Services.OrderApi.Models.Messages
{
    /// <summary>
    /// Base contract for all messages published to RabbitMQ.
    /// </summary>
    public abstract class BaseMessage
    {
        public Guid MessageId { get; init; } = Guid.NewGuid();
        public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
        public abstract string MessageType { get; }   // e.g. "order.created"
        public string Version { get; init; } = "1.0";
    }

    /*public sealed class OrderCreatedMessage : BaseMessage
    {
        public override string MessageType => "order.created";
        public Guid OrderId { get; init; }
        public decimal Total { get; init; }
        public string CustomerEmail { get; init; } = default!;
    }*/
}