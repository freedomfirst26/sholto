using Sholto.Data.Messaging;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Harness.State;

/// <summary>Remembers the last <see cref="TransitionChanged"/> and <see cref="TransitionSettingsChanged"/> the App published, and the stages it passed through, so a harness run can report
/// where the phrase transition stands when the scenario ends. A state event, so a late subscriber still gets it.</summary>
public sealed class TransitionWatch : ITransitionWatch, IEventHandler<TransitionChanged>, IEventHandler<TransitionSettingsChanged>
{
    private readonly IDisposable _subscription;
    private readonly IDisposable _settingsSubscription;

    /// <summary>Subscribes to <paramref name="subscriber"/> at once.</summary>
    public TransitionWatch(IEventSubscriber subscriber)
    {
        _subscription = subscriber.Subscribe<TransitionChanged>(this);
        _settingsSubscription = subscriber.Subscribe<TransitionSettingsChanged>(this);
    }

    /// <summary>The last transition state published, or null before the App published any.</summary>
    public TransitionChanged? Latest { get; private set; }

    /// <summary>Every stage the transition went through, in order, one entry per change of stage.</summary>
    public IReadOnlyList<TransitionStage> Stages => _stages;

    private readonly List<TransitionStage> _stages = [];

    public TransitionSettingsChanged? Settings { get; private set; }

    public void Handle(in TransitionSettingsChanged e) => Settings = e;

    public void Handle(in TransitionChanged e)
    {
        if (Latest?.Stage != e.Stage) _stages.Add(e.Stage);
        Latest = e;
    }
}
