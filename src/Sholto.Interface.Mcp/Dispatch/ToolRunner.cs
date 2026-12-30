using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Assistant;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Dispatch;

/// <summary>Hops a call onto the app thread and polls its outcome on the frame clock. The caller waits off the app
/// thread, under a hard ceiling, so a stalled app thread or frame clock still ends in an answer.</summary>
public sealed class ToolRunner(IToolCatalog catalog, IAppThread appThread, IFrameClock clock, IToolReplies replies,
    IOptions<McpOptions> options, TimeProvider time, ILog log, IEventPublisher? publisher = null) : IToolRunner, IFrameTickHandler
{
    /// <summary>After the app core (0 to 99) has acted on the tick, and after the first interfaces (100).</summary>
    private const int FrameOrder = 150;

    private const string ShuttingDown = "Sholto is closing, or its AI assistant switch was turned off";
    private const string Cancelled = "cancelled";

    private readonly IToolCatalog _catalog = catalog;
    private readonly IAppThread _appThread = appThread;
    private readonly IFrameClock _clock = clock;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;
    private readonly TimeProvider _time = time;
    private readonly ILog _log = log;
    private readonly IEventPublisher? _publisher = publisher;
    private int _activeCalls;

    // App thread only.
    private readonly List<ToolCall> _pending = [];
    private bool _disposed;

    public void Start() => _clock.Subscribe(this, FrameOrder);

    public async Task<ToolResult> RunAsync(string name, JsonElement arguments, CancellationToken cancel)
    {
        if (cancel.IsCancellationRequested) return _replies.Error(Cancelled);

        // Cloned before the hop: the caller may dispose its document as soon as it has the task.
        var call = new ToolCall(name, arguments.Clone());
        ActivityStarted();
        _appThread.Post(() => Begin(call));
        try
        {
            return await call.Answer.Task
                .WaitAsync(TimeSpan.FromSeconds(_options.CallCeilingSeconds), _time, cancel)
                .ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            call.Abandon();
            var seconds = _options.CallCeilingSeconds.ToString(CultureInfo.InvariantCulture);
            return _replies.Error($"Sholto did not answer '{name}' within {seconds} s");
        }
        catch (OperationCanceledException)
        {
            call.Abandon();
            return _replies.Error(Cancelled);
        }
        finally
        {
            ActivityStopped();
        }
    }

    private void ActivityStarted() =>
        _appThread.Post(() =>
        {
            if (++_activeCalls == 1) _publisher?.Publish(new McpActivityChanged(true));
        });

    private void ActivityStopped() =>
        _appThread.Post(() =>
        {
            if (--_activeCalls == 0) _publisher?.Publish(new McpActivityChanged(false));
        });

    public void OnFrame(DateTime now)
    {
        for (var i = 0; i < _pending.Count;)
        {
            if (IsOver(_pending[i], now)) _pending.RemoveAt(i);
            else i++;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _clock.Unsubscribe(this);
        foreach (var call in _pending) call.Answer.TrySetResult(_replies.Error(ShuttingDown));
        _pending.Clear();
    }

    private void Begin(ToolCall call)
    {
        if (call.Abandoned) return;
        if (_disposed)
        {
            call.Answer.TrySetResult(_replies.Error(ShuttingDown));
            return;
        }
        if (_catalog.Find(call.Name) is not { } tool)
        {
            call.Answer.TrySetResult(_replies.Error($"unknown tool '{call.Name}'"));
            return;
        }

        try
        {
            var outcome = tool.Invoke(new ToolArguments(call.Arguments));
            if (outcome.Result is { } result)
            {
                call.Answer.TrySetResult(result);
                return;
            }
            call.Outcome = outcome;
            call.TicksLeft = _options.SettleFrames;
            call.Deadline = _clock.Now + outcome.Timeout;
            _pending.Add(call);
        }
        catch (Exception ex)
        {
            call.Answer.TrySetResult(Fault(call, ex));
        }
    }

    /// <summary>Gives a pending call its tick. True when it needs no more of them.</summary>
    private bool IsOver(ToolCall call, DateTime now)
    {
        if (call.Abandoned) return true;
        if (call.TicksLeft > 0 && --call.TicksLeft > 0) return false;

        try
        {
            var outcome = call.Outcome!;
            var ready = outcome.Ready?.Invoke() ?? true;
            if (!ready && now < call.Deadline) return false;
            call.Answer.TrySetResult(outcome.Then!(ready));
        }
        catch (Exception ex)
        {
            call.Answer.TrySetResult(Fault(call, ex));
        }
        return true;
    }

    private ToolResult Fault(ToolCall call, Exception ex)
    {
        if (ex is ToolArgumentException) return _replies.Error(ex.Message);
        _log.Error($"tool '{call.Name}' failed: {ex}");
        return _replies.Error($"'{call.Name}' failed inside Sholto: {ex.Message}");
    }
}
