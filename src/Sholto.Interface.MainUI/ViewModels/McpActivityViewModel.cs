using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Sholto.Data.Assistant;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Lights the robot in the top bar while an MCP call is in flight, and for a short hold after it ends. The
/// assistant switch's state only changes the tooltip.</summary>
public sealed class McpActivityViewModel : IEventHandler<McpActivityChanged>, IEventHandler<AssistantAccessChanged>, IDisposable, INotifyPropertyChanged
{
    private readonly IAppThread _appThread;
    private readonly TimeProvider _time;
    private readonly McpActivityOptions _options;
    private readonly IDisposable _activitySubscription;
    private readonly IDisposable _assistantSubscription;
    private bool _assistantOn;
    private bool _active;
    private DateTimeOffset? _litUntil;
    private ITimer? _timer;

    public McpActivityViewModel(IEventSubscriber subscriber, IAppThread appThread, TimeProvider time, IOptions<McpActivityOptions> options)
    {
        _appThread = appThread;
        _time = time;
        _options = options.Value;
        _activitySubscription = subscriber.Subscribe<McpActivityChanged>(this);
        _assistantSubscription = subscriber.Subscribe<AssistantAccessChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsLit => _active || (_litUntil is { } until && _time.GetUtcNow() < until);

    public string Tooltip => !_assistantOn ? "AI assistant is off"
        : IsLit ? "AI assistant is working"
        : "AI assistant is on, no activity";

    void IEventHandler<McpActivityChanged>.Handle(in McpActivityChanged e)
    {
        if (e.Active)
        {
            _active = true;
            _litUntil = null;
            _timer?.Dispose();
            _timer = null;
        }
        else
        {
            _active = false;
            _litUntil = _time.GetUtcNow() + _options.Hold;
            StartTimer();
        }
        NotifyState();
    }

    void IEventHandler<AssistantAccessChanged>.Handle(in AssistantAccessChanged e)
    {
        _assistantOn = e.On;
        Notify(nameof(Tooltip));
    }

    /// <summary>Ends the hold once it has passed and stops the timer when nothing is left to age out.</summary>
    internal void Refresh()
    {
        if (!IsLit)
        {
            _litUntil = null;
            _timer?.Dispose();
            _timer = null;
        }
        NotifyState();
    }

    private void StartTimer() =>
        _timer ??= _time.CreateTimer(_ => _appThread.Post(Refresh), null, _options.RefreshInterval, _options.RefreshInterval);

    public void Dispose()
    {
        _timer?.Dispose();
        _activitySubscription.Dispose();
        _assistantSubscription.Dispose();
    }

    private void NotifyState()
    {
        Notify(nameof(IsLit));
        Notify(nameof(Tooltip));
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
