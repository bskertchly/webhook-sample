using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace RealtimeWebhooks.Infrastructure.Webhooks;

public interface IWebhookEntityAdapter
{
    Type EntityType { get; }
    string AggregateType { get; }
    Guid GetId(EntityEntry entry);
    string GetEventType(EntityEntry entry);
    string BuildPayloadJson(EntityEntry entry, bool isDelete);
}

public interface IWebhookEntityAdapter<TEntity> : IWebhookEntityAdapter where TEntity : class
{
    Guid GetId(TEntity entity);
    string GetResourceUrl(TEntity entity);
    object BuildDeletedSnapshot(TEntity entity);
}
