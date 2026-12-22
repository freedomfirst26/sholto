using System.Collections.Concurrent;
using Sholto.Data.Timing;

namespace Sholto.Interface.Mcp.Tests.Doubles;

/// <summary>An app thread that holds posted work until the test calls <see cref="Drain"/>. Posting is thread-safe.</summary>
public sealed class QueuedAppThread : IAppThread
{
    private readonly ConcurrentQueue<Action> _queue = new();
    private int? _drainingThread;

    public int Pending => _queue.Count;

    public bool IsCurrent => _drainingThread == Environment.CurrentManagedThreadId;

    public void Post(Action action) => _queue.Enqueue(action);

    /// <summary>Runs everything posted, on the caller, including what that work posts.</summary>
    public void Drain()
    {
        _drainingThread = Environment.CurrentManagedThreadId;
        try
        {
            while (_queue.TryDequeue(out var action)) action();
        }
        finally { _drainingThread = null; }
    }
}
