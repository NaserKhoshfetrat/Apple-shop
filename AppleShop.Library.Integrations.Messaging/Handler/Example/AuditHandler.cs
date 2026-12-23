using AppleShop.Library.Integrations.Messaging.Abstractions;
using Microsoft.Extensions.Logging;

namespace AppleShop.Library.Integrations.Messaging.Handler.Example
{
    public class AuditHandler : IMessageHandler<string>
    {
        //todo: register in DI container:
        //builder.Services.AddMessageHandler<AuditHandler, string>();

        public string QueueName => "audit_queue";

        private readonly ILogger<AuditHandler> _logger;
        public AuditHandler(ILogger<AuditHandler> logger) => _logger = logger;

        public Task HandleAsync(string message, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Audit: {Message}", message);
            return Task.CompletedTask;
        }
    }
}