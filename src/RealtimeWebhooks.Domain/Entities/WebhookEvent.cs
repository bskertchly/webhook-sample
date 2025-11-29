namespace RealtimeWebhooks.Domain.Entities;

public class WebhookEvent
{
    public Guid Id { get; set; }
    public string AggregateType { get; set; } = default!;
    public Guid AggregateId { get; set; }
    public string EventType { get; set; } = default!;
    public string PayloadJson { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? QueuedAt { get; set; }  // When successfully enqueued for dispatch
    public DateTimeOffset? ProcessedAt { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? NextAttemptAfter { get; set; }
    public DateTimeOffset? FailedAt { get; set; }  // Terminal failure timestamp
    public string? LastError { get; set; }
    public int RetryCount { get; set; }
    public bool IsPermanentlyFailed => FailedAt.HasValue;
}