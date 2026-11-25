namespace AppleShop.Services.OrderApi.Integrations.Messaging.QueueConsumer
{
    public interface IOrderQueuedHandler { Task HandleAsync(string raw, CancellationToken ct); }
}