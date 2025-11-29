using RealtimeWebhooks.Domain.Entities;

namespace RealtimeWebhooks.Infrastructure.Webhooks;

public interface IWebhookProcessor
{
    Task ProcessAsync(WebhookEvent webhookEvent, CancellationToken cancellationToken = default);
}
