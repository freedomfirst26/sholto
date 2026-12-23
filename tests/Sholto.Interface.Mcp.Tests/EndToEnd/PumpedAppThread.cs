using System.Collections.Concurrent;
using Sholto.Data.Timing;

namespace Sholto.Interface.Mcp.Tests.EndToEnd;

/// <summary>A real app thread for tests: one thread that runs what is posted and ticks the frame clock, until disposed.</summary>
public sealed class PumpedAppThread : IAppThread, IDisposable
{
    private readonly TimeSpan _pause = TimeSpan.FromMilliseconds(2);
    private readonly ConcurrentQueue<Action> _queue = new();
    private readonly ManualFrameClock _clock;
    private readonly Thread _thread;
    private volatile bool _stopping;

    public PumpedAppThread(ManualFrameClock clock)
    {
        _clock = clock;
        _thread = new Thread(Pump) { IsBackground = true, Name = "app thread" };
        _thread.Start();
    }

    public bool IsCurrent => Thread.CurrentThread == _thread;

    public void Post(Action action) => _queue.Enqueue(action);

    /// <summary>Runs the work on the app thread and waits for it. A fault in it is thrown here.</summary>
    public void Run(Action action)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(() =>
        {
            try
            {
                action();
                done.SetResult();
            }
            catch (Exception ex)
            {
                done.SetException(ex);
            }
        });
        done.Task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _stopping = true;
        _thread.Join();
    }

    private void Pump()
    {
        while (!_stopping)
        {
            while (_queue.TryDequeue(out var action)) action();
            _clock.Tick();
            Thread.Sleep(_pause);
        }
    }
}
