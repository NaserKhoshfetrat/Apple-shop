namespace AppleShop.Services.OrderApi.Integrations.Messaging.Queue.QueueConsumerHandler
{
    public interface IOrderQueuedHandler { Task HandleAsync(string raw, CancellationToken ct); }
}