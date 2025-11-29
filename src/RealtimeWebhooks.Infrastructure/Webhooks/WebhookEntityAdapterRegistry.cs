using System.Collections.Concurrent;

namespace RealtimeWebhooks.Infrastructure.Webhooks;

public class WebhookEntityAdapterRegistry : IWebhookEntityAdapterRegistry
{
    private readonly ConcurrentDictionary<Type, IWebhookEntityAdapter> _adapters = new();

    public void Register(IWebhookEntityAdapter adapter)
    {
        _adapters[adapter.EntityType] = adapter;
    }

    public IWebhookEntityAdapter? GetAdapter(Type entityType)
    {
        _adapters.TryGetValue(entityType, out var adapter);
        return adapter;
    }

    public bool IsTracked(Type entityType)
    {
        return _adapters.ContainsKey(entityType);
    }
}
