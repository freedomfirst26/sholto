using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.Interface.Mcp.SetListTools;

/// <inheritdoc cref="ISetListReplies"/>
/// <remarks>Subscribes once, at the first write. An answer nobody waits for is ignored. A tool stops waiting after
/// <see cref="McpOptions.SetListWaitSeconds"/>, so a wait older than that is cancelled and dropped at the next write.
/// App thread only.</remarks>
public sealed class SetListReplies(IEventSubscriber subscriber, IOptions<McpOptions> options, TimeProvider time)
    : ISetListReplies, IEventHandler<SetListWriteFinished>, IDisposable
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly TimeSpan _wait = TimeSpan.FromSeconds(options.Value.SetListWaitSeconds);
    private readonly TimeProvider _time = time;
    private readonly Dictionary<Guid, (TaskCompletionSource<SetListWriteFinished> Answer, long Since)> _waiting = [];
    private IDisposable? _subscription;

    public Task<SetListWriteFinished> Expect(Guid requestId)
    {
        _subscription ??= _subscriber.Subscribe(this);
        DropAbandoned();
        var answer = new TaskCompletionSource<SetListWriteFinished>(TaskCreationOptions.RunContinuationsAsynchronously);
        _waiting.Add(requestId, (answer, _time.GetTimestamp()));
        return answer.Task;
    }

    public void Handle(in SetListWriteFinished e)
    {
        if (_waiting.Remove(e.RequestId, out var waiting)) waiting.Answer.TrySetResult(e);
    }

    public void Dispose() => _subscription?.Dispose();

    private void DropAbandoned()
    {
        foreach (var (id, waiting) in _waiting)
        {
            if (_time.GetElapsedTime(waiting.Since) <= _wait) continue;
            _waiting.Remove(id);
            waiting.Answer.TrySetCanceled();
        }
    }
}
