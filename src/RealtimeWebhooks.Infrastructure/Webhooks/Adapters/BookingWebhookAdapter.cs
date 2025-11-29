using RealtimeWebhooks.Domain.Entities;

namespace RealtimeWebhooks.Infrastructure.Webhooks.Adapters;

public class BookingWebhookAdapter : WebhookEntityAdapterBase<Booking>
{
    private readonly string _baseUrl;

    public BookingWebhookAdapter(string baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
    }

    public override string AggregateType => "Booking";

    public override Guid GetId(Booking entity) => entity.Id;

    public override string GetResourceUrl(Booking entity) => $"{_baseUrl}/api/bookings/{entity.Id}";

    public override object BuildDeletedSnapshot(Booking entity) => new
    {
        id = entity.Id,
        customerEmail = entity.CustomerEmail,
        start = entity.Start,
        end = entity.End,
        status = entity.Status,
        createdAt = entity.CreatedAt,
        updatedAt = entity.UpdatedAt
    };
}
