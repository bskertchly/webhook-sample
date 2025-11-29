namespace RealtimeWebhooks.Infrastructure.BackgroundServices;

public interface IWebhookEventQueue
{
    void Enqueue(Guid eventId);
    bool TryEnqueue(Guid eventId);
    ValueTask<Guid> DequeueAsync(CancellationToken cancellationToken);
}
