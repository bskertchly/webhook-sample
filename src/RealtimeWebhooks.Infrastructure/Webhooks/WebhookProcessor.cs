using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RealtimeWebhooks.Domain.Entities;
using RealtimeWebhooks.Infrastructure.Data;

namespace RealtimeWebhooks.Infrastructure.Webhooks;

public class WebhookProcessor : IWebhookProcessor
{
    private const int MaxRetries = 5;

    private readonly AppDbContext _db;
    private readonly ILogger<WebhookProcessor> _logger;

    public WebhookProcessor(AppDbContext db, ILogger<WebhookProcessor> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task ProcessAsync(WebhookEvent webhookEvent, CancellationToken cancellationToken = default)
    {
        var attemptTime = DateTimeOffset.UtcNow;

        try
        {
            // TODO: Replace with actual HTTP webhook call
            _logger.LogInformation(
                "Sending webhook {EventType} for {AggregateType} {AggregateId}",
                webhookEvent.EventType,
                webhookEvent.AggregateType,
                webhookEvent.AggregateId);

            // Simulate webhook call
            await Task.Delay(50, cancellationToken);

            await _db.WebhookEvents
                .Where(e => e.Id == webhookEvent.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(e => e.ProcessedAt, attemptTime)
                    .SetProperty(e => e.LastAttemptAt, attemptTime)
                    .SetProperty(e => e.LastError, (string?)null)
                    .SetProperty(e => e.NextAttemptAfter, (DateTimeOffset?)null),
                    cancellationToken);

            _logger.LogInformation("Successfully sent webhook for event {EventId}", webhookEvent.Id);
        }
        catch (Exception ex)
        {
            var newRetryCount = webhookEvent.RetryCount + 1;

            if (newRetryCount >= MaxRetries)
            {
                _logger.LogError(ex,
                    "Webhook event {EventId} permanently failed after {MaxRetries} attempts",
                    webhookEvent.Id, MaxRetries);

                await _db.WebhookEvents
                    .Where(e => e.Id == webhookEvent.Id)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(e => e.LastError, $"Max retries exceeded. Last error: {ex.Message}")
                        .SetProperty(e => e.RetryCount, newRetryCount)
                        .SetProperty(e => e.LastAttemptAt, attemptTime)
                        .SetProperty(e => e.FailedAt, attemptTime)
                        .SetProperty(e => e.NextAttemptAfter, (DateTimeOffset?)null),
                        cancellationToken);
            }
            else
            {
                _logger.LogWarning(ex,
                    "Failed to send webhook for event {EventId} (attempt {Attempt}/{MaxRetries})",
                    webhookEvent.Id, newRetryCount, MaxRetries);

                var backoffDelay = CalculateBackoffDelay(newRetryCount);
                var nextAttempt = attemptTime.Add(backoffDelay);

                await _db.WebhookEvents
                    .Where(e => e.Id == webhookEvent.Id)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(e => e.LastError, ex.Message)
                        .SetProperty(e => e.RetryCount, newRetryCount)
                        .SetProperty(e => e.LastAttemptAt, attemptTime)
                        .SetProperty(e => e.NextAttemptAfter, nextAttempt),
                        cancellationToken);
            }
        }
    }

    private static TimeSpan CalculateBackoffDelay(int retryCount)
    {
        // Exponential backoff: 1min, 2min, 4min, 8min, 16min
        var delayMinutes = Math.Pow(2, retryCount - 1);
        return TimeSpan.FromMinutes(Math.Min(delayMinutes, 60));
    }
}
