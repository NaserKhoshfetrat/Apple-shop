namespace AppleShop.Library.Integrations.Messaging.Models
{
    public class RabbitMQQueueSettings
    {
        //public string QueueName { get; set; } = "my_offline_queue";

        //public string BindingRoutingKey { get; set; } = "order.created.*";

        public string QueueName { get; set; } = string.Empty;
         //<summary>Binding pattern used to bind the queue to the exchange (supports wildcards).</summary>
        public string BindingRoutingKey { get; set; } = string.Empty;
        public ushort PrefetchCount { get; set; } = 10;
    }

    public class RabbitMQSettings
    {
        public string HostName { get; set; } = "localhost";
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public int Port { get; set; } = 5672;
        public string ExchangeName { get; set; } = "my_topic_exchange";

        /// <summary>Keyed by QueueName.</summary>
        public Dictionary<string, RabbitMQQueueSettings> Queues { get; set; } = new();

        /// <summary>Default concrete routing key used when publishing (no wildcards).</summary>
        public string DefaultPublishRoutingKey { get; set; } = "order.created.us";
    }
}