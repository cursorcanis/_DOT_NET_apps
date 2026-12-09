using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace RecipeBox.Web.Recipes;

public enum ActivityKind { Created, Updated, Deleted, Viewed }

public sealed record RecipeActivity(ActivityKind Kind, int RecipeId, string Title, string? User, DateTimeOffset At);

/// <summary>
/// In-process pub/sub for recipe activity. Two consumers:
/// the Blazor <c>/activity</c> page (interactive server component) and the
/// <c>GET /api/activity</c> Server-Sent Events endpoint (.NET 10 <c>TypedResults.ServerSentEvents</c>).
/// </summary>
public sealed class ActivityFeed
{
    private const int HistorySize = 25;

    private readonly Lock _gate = new();   // .NET 9 System.Threading.Lock
    private readonly LinkedList<RecipeActivity> _history = new();
    private readonly List<Channel<RecipeActivity>> _subscribers = [];

    public IReadOnlyList<RecipeActivity> Recent
    {
        get { lock (_gate) return [.. _history]; }
    }

    public void Publish(RecipeActivity activity)
    {
        Channel<RecipeActivity>[] targets;
        lock (_gate)
        {
            _history.AddFirst(activity);
            if (_history.Count > HistorySize) _history.RemoveLast();
            targets = [.. _subscribers];
        }
        foreach (var channel in targets)
        {
            channel.Writer.TryWrite(activity);   // bounded + DropOldest: a slow reader never blocks writers
        }
    }

    public async IAsyncEnumerable<RecipeActivity> SubscribeAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var channel = Channel.CreateBounded<RecipeActivity>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        });
        lock (_gate) _subscribers.Add(channel);
        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(cancellationToken))
            {
                yield return item;
            }
        }
        finally
        {
            lock (_gate) _subscribers.Remove(channel);
        }
    }
}
