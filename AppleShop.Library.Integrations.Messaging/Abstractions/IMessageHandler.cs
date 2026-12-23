namespace AppleShop.Library.Integrations.Messaging.Abstractions
{
    /// <summary>
    /// Marker interface — allows the consumer to discover all handlers
    /// without knowing their generic type at compile time.
    /// </summary>
    public interface IMessageHandler
    {
        string QueueName { get; }
    }

    /// <summary>
    /// Typed handler. TMessage is the deserialized payload type.
    /// </summary>
    public interface IMessageHandler<TMessage> : IMessageHandler
    {
        Task HandleAsync(TMessage message, CancellationToken cancellationToken);
    }
}
