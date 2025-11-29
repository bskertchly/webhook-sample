using System.Threading.Channels;

namespace RealtimeWebhooks.Infrastructure.BackgroundServices;

public class WebhookEventQueue : IWebhookEventQueue
{
    private readonly Channel<Guid> _channel;

    public WebhookEventQueue(int capacity = 1000)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        };
        _channel = Channel.CreateBounded<Guid>(options);
    }

    public void Enqueue(Guid eventId)
    {
        if (!_channel.Writer.TryWrite(eventId))
        {
            // Block until space is available
            _channel.Writer.WriteAsync(eventId).AsTask().GetAwaiter().GetResult();
        }
    }

    public bool TryEnqueue(Guid eventId)
    {
        return _channel.Writer.TryWrite(eventId);
    }

    public ValueTask<Guid> DequeueAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAsync(cancellationToken);
    }
}
