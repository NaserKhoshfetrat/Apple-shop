namespace AppleShop.Services.Email.Models.Messages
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
}