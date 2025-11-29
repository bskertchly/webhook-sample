using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace RealtimeWebhooks.Infrastructure.Webhooks;

public abstract class WebhookEntityAdapterBase<TEntity> : IWebhookEntityAdapter<TEntity> where TEntity : class
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public Type EntityType => typeof(TEntity);
    public abstract string AggregateType { get; }

    public abstract Guid GetId(TEntity entity);
    public abstract string GetResourceUrl(TEntity entity);
    public abstract object BuildDeletedSnapshot(TEntity entity);

    public Guid GetId(EntityEntry entry) => GetId((TEntity)entry.Entity);

    public string GetEventType(EntityEntry entry)
    {
        var action = entry.State switch
        {
            EntityState.Added => "created",
            EntityState.Modified => "updated",
            EntityState.Deleted => "deleted",
            _ => throw new InvalidOperationException($"Unexpected entity state: {entry.State}")
        };
        return $"{AggregateType.ToLowerInvariant()}.{action}";
    }

    public string BuildPayloadJson(EntityEntry entry, bool isDelete)
    {
        var entity = (TEntity)entry.Entity;

        object payload;
        if (isDelete)
        {
            payload = new
            {
                resourceUrl = (string?)null,
                snapshot = BuildDeletedSnapshot(entity)
            };
        }
        else
        {
            payload = new
            {
                resourceUrl = GetResourceUrl(entity)
            };
        }

        return JsonSerializer.Serialize(payload, JsonOptions);
    }
}
