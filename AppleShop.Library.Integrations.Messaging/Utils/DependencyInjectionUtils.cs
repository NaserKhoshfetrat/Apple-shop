using AppleShop.Library.Integrations.Messaging.Abstractions;
using AppleShop.Library.Integrations.Messaging.Models;
using AppleShop.Library.Integrations.Messaging.Service.RabbitMQ;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AppleShop.Library.Integrations.Messaging.Utils
{
    public static class DependencyInjectionUtils
    {

        //warning: in the host app defines what happens with a message receiving i.e: builder.Services.AddMessageHandler<OrderCreatedHandler, OrderCreatedEvent>();
        public static void ConfigureServices(this IHostApplicationBuilder builder)
        {
            /*
           {
  "RabbitMQ": {
    "HostName": "localhost",
    "UserName": "guest",
    "Password": "guest",
    "Port": 5672,
    "ExchangeName": "my_topic_exchange",
    "DefaultPublishRoutingKey": "order.created.us",
    "Queues": {
      "orders_queue": {
        "QueueName": "orders_queue",
        "BindingRoutingKey_orderCreated": "order.created.*",
        "PrefetchCount": 10
      },
      "audit_queue": {
        "QueueName": "audit_queue",
        "BindingRoutingKey": "audit.#",
        "PrefetchCount": 5
      }
    }
  }
}
}
             */

            // Bind settings from appsettings.json
            builder.Services.Configure<RabbitMQSettings>(builder.Configuration.GetSection("RabbitMQ"));

            // todo: The host app defines what happens with a message
            //builder.Services.AddScoped<IMessageHandler, MessageHandler>();
            //builder.Services.AddMessageHandler<OrderCreatedHandler, OrderCreatedEvent>();
            //builder.Services.AddMessageHandler<AuditHandler, string>();

            // Register Publisher (Scoped or Singleton is fine; Singleton is typical for stateless services)
            builder.Services.AddSingleton<IRabbitMQPublisher, RabbitMQPublisher>();

            // Register Consumer as a Hosted Service (Singleton lifetime is managed by the host)
            builder.Services.AddHostedService<RabbitMQConsumerService>();
        }

        public static IServiceCollection AddMessageHandler<THandler, TMessage>(this IServiceCollection services)
          where THandler : class, IMessageHandler<TMessage>
        {
            // Register every handler as both its concrete type and the marker interface,
            // so the consumer's IEnumerable<IMessageHandler> enumerates them all
            // and DispatchAsync can resolve the typed interface per message.

            services.AddScoped<THandler>();
            services.AddScoped<IMessageHandler<TMessage>>(sp => sp.GetRequiredService<THandler>());
            services.AddScoped<IMessageHandler>(sp => sp.GetRequiredService<THandler>());
            return services;
        }
    }
}