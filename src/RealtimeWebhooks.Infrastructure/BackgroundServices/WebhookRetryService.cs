using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RealtimeWebhooks.Infrastructure.Data;
using RealtimeWebhooks.Infrastructure.Webhooks;

namespace RealtimeWebhooks.Infrastructure.BackgroundServices;

public class WebhookRetryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WebhookRetryService> _logger;
    private readonly TimeSpan _retryInterval = TimeSpan.FromMinutes(5);

    public WebhookRetryService(
        IServiceScopeFactory scopeFactory,
        ILogger<WebhookRetryService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Webhook retry service starting");

        // Wait for database initialization
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessFailedWebhooksAsync(stoppingToken);
                await Task.Delay(_retryInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in webhook retry service");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        _logger.LogInformation("Webhook retry service stopping");
    }

    private async Task ProcessFailedWebhooksAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<IWebhookProcessor>();

        // Process events that need retry (failed at least once and due for retry)
        await ProcessRetryEventsAsync(db, processor, cancellationToken);

        // Process orphaned events (never attempted, e.g., queue was full during enqueue)
        await ProcessOrphanedEventsAsync(db, processor, cancellationToken);
    }

    private async Task ProcessRetryEventsAsync(AppDbContext db, IWebhookProcessor processor, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        // Retry events that have been attempted at least once and are due for retry.
        // This prevents racing with the normal dispatcher on fresh events.
        var eventsToRetry = await db.WebhookEvents
            .Where(e => e.ProcessedAt == null)
            .Where(e => e.FailedAt == null)
            .Where(e => e.LastAttemptAt != null)
            .Where(e => e.NextAttemptAfter != null && e.NextAttemptAfter <= now)
            .OrderBy(e => e.NextAttemptAfter)
            .Take(100)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (eventsToRetry.Count == 0)
            return;

        _logger.LogInformation("Retrying {Count} failed webhook events", eventsToRetry.Count);

        foreach (var webhookEvent in eventsToRetry)
        {
            await ProcessEventSafelyAsync(db, processor, webhookEvent.Id, cancellationToken);
        }
    }

    private async Task ProcessOrphanedEventsAsync(AppDbContext db, IWebhookProcessor processor, CancellationToken cancellationToken)
    {
        var staleThreshold = DateTimeOffset.UtcNow.AddMinutes(-1);

        // Pick up orphaned events that failed to queue (QueuedAt == null).
        // Events that are successfully queued have QueuedAt set, so they won't be picked up here.
        // Only process events older than 1 minute to give the interceptor time to mark QueuedAt.
        var orphanedEvents = await db.WebhookEvents
            .Where(e => e.ProcessedAt == null)
            .Where(e => e.FailedAt == null)
            .Where(e => e.LastAttemptAt == null)
            .Where(e => e.QueuedAt == null) // Never successfully queued
            .Where(e => e.CreatedAt < staleThreshold)
            .OrderBy(e => e.CreatedAt)
            .Take(50)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (orphanedEvents.Count == 0)
            return;

        _logger.LogInformation("Processing {Count} orphaned webhook events", orphanedEvents.Count);

        foreach (var webhookEvent in orphanedEvents)
        {
            await ProcessEventSafelyAsync(db, processor, webhookEvent.Id, cancellationToken);
        }
    }

    private async Task ProcessEventSafelyAsync(AppDbContext db, IWebhookProcessor processor, Guid eventId, CancellationToken cancellationToken)
    {
        try
        {
            // Re-fetch to ensure we have latest state
            var currentEvent = await db.WebhookEvents
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == eventId && e.ProcessedAt == null && e.FailedAt == null, cancellationToken);

            if (currentEvent is null)
                return;

            // Processor handles all failure marking including FailedAt
            await processor.ProcessAsync(currentEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            // Log but continue - processor already marked the event appropriately
            _logger.LogError(ex, "Unexpected error processing webhook event {EventId}", eventId);
        }
    }
}
