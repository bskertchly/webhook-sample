namespace RealtimeWebhooks.Infrastructure.Webhooks;

public interface IWebhookEntityAdapterRegistry
{
    void Register(IWebhookEntityAdapter adapter);
    IWebhookEntityAdapter? GetAdapter(Type entityType);
    bool IsTracked(Type entityType);
}
