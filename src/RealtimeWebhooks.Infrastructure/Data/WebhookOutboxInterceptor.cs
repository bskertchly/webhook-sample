using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RealtimeWebhooks.Domain.Entities;
using RealtimeWebhooks.Infrastructure.BackgroundServices;
using RealtimeWebhooks.Infrastructure.Webhooks;

namespace RealtimeWebhooks.Infrastructure.Data;

public class WebhookOutboxInterceptor : SaveChangesInterceptor
{
    private readonly IWebhookEventQueue _queue;
    private readonly IWebhookEntityAdapterRegistry _registry;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WebhookOutboxInterceptor> _logger;

    // Scoped to each SaveChanges call - cleared on success or failure
    private readonly ConcurrentBag<Guid> _pendingEventIds = new();

    public WebhookOutboxInterceptor(
        IWebhookEventQueue queue,
        IWebhookEntityAdapterRegistry registry,
        IServiceScopeFactory scopeFactory,
        ILogger<WebhookOutboxInterceptor> logger)
    {
        _queue = queue;
        _registry = registry;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CreateOutboxEvents(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CreateOutboxEvents(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(
        SaveChangesCompletedEventData eventData,
        int result)
    {
        EnqueuePendingEventsAsync().GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        await EnqueuePendingEventsAsync();
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        ClearPendingEvents();
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        ClearPendingEvents();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void CreateOutboxEvents(DbContext? context)
    {
        if (context is null) return;

        var utcNow = DateTimeOffset.UtcNow;
        var newEventIds = new List<Guid>();

        var entries = context.ChangeTracker
            .Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            var entityType = entry.Entity.GetType();
            var adapter = _registry.GetAdapter(entityType);

            if (adapter is null) continue;

            var isDelete = entry.State == EntityState.Deleted;
            var webhookEvent = new WebhookEvent
            {
                Id = Guid.NewGuid(),
                AggregateType = adapter.AggregateType,
                AggregateId = adapter.GetId(entry),
                EventType = adapter.GetEventType(entry),
                PayloadJson = adapter.BuildPayloadJson(entry, isDelete),
                CreatedAt = utcNow
            };

            context.Set<WebhookEvent>().Add(webhookEvent);
            newEventIds.Add(webhookEvent.Id);
        }

        foreach (var eventId in newEventIds)
        {
            _pendingEventIds.Add(eventId);
        }

        if (newEventIds.Count > 0)
        {
            _logger.LogInformation("Created {Count} webhook outbox events", newEventIds.Count);
        }
    }

    private async Task EnqueuePendingEventsAsync()
    {
        var eventIds = new List<Guid>();
        while (_pendingEventIds.TryTake(out var eventId))
        {
            eventIds.Add(eventId);
        }

        if (eventIds.Count == 0) return;

        var enqueuedIds = new List<Guid>();
        foreach (var eventId in eventIds)
        {
            if (_queue.TryEnqueue(eventId))
            {
                enqueuedIds.Add(eventId);
            }
            else
            {
                _logger.LogWarning(
                    "Queue full, event {EventId} will be picked up by retry service",
                    eventId);
            }
        }

        if (enqueuedIds.Count > 0)
        {
            _logger.LogInformation("Enqueued {Count} webhook events for processing", enqueuedIds.Count);

            // Mark successfully enqueued events with QueuedAt timestamp synchronously
            // to prevent race with orphan scanner in WebhookRetryService
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = DateTimeOffset.UtcNow;

                await db.WebhookEvents
                    .Where(e => enqueuedIds.Contains(e.Id))
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(e => e.QueuedAt, now));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to mark events as queued - retry service may pick them up");
            }
        }
    }

    private void ClearPendingEvents()
    {
        var clearedCount = 0;
        while (_pendingEventIds.TryTake(out _))
        {
            clearedCount++;
        }

        if (clearedCount > 0)
        {
            _logger.LogDebug("Cleared {Count} pending webhook events due to SaveChanges failure", clearedCount);
        }
    }
}
