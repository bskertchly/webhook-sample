using RealtimeWebhooks.Domain.Entities;

namespace RealtimeWebhooks.Infrastructure.Webhooks.Adapters;

public class CustomerWebhookAdapter : WebhookEntityAdapterBase<Customer>
{
    private readonly string _baseUrl;

    public CustomerWebhookAdapter(string baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
    }

    public override string AggregateType => "Customer";

    public override Guid GetId(Customer entity) => entity.Id;

    public override string GetResourceUrl(Customer entity) => $"{_baseUrl}/api/customers/{entity.Id}";

    public override object BuildDeletedSnapshot(Customer entity) => new
    {
        id = entity.Id,
        email = entity.Email,
        name = entity.Name,
        phone = entity.Phone,
        createdAt = entity.CreatedAt,
        updatedAt = entity.UpdatedAt
    };
}
