namespace RealtimeWebhooks.Domain.Events;

public record BookingEvent(
    Guid BookingId,
    string CustomerEmail,
    DateTimeOffset Start,
    DateTimeOffset End,
    string Status,
    string EventType);