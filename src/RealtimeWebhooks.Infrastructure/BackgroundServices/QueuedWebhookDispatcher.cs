using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RealtimeWebhooks.Infrastructure.Data;
using RealtimeWebhooks.Infrastructure.Webhooks;

namespace RealtimeWebhooks.Infrastructure.BackgroundServices;

public class QueuedWebhookDispatcher : BackgroundService
{
    private readonly IWebhookEventQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<QueuedWebhookDispatcher> _logger;

    public QueuedWebhookDispatcher(
        IWebhookEventQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<QueuedWebhookDispatcher> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Webhook dispatcher starting");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var eventId = await _queue.DequeueAsync(stoppingToken);

                try
                {
                    await ProcessEventAsync(eventId, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing webhook event {EventId}", eventId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during shutdown
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Critical error in webhook dispatcher");
            throw;
        }

        _logger.LogInformation("Webhook dispatcher stopping");
    }

    private async Task ProcessEventAsync(Guid eventId, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<IWebhookProcessor>();

        var webhookEvent = await db.WebhookEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eventId && e.ProcessedAt == null, cancellationToken);

        if (webhookEvent is null)
        {
            _logger.LogDebug("Event {EventId} already processed or not found", eventId);
            return;
        }

        await processor.ProcessAsync(webhookEvent, cancellationToken);
    }
}
