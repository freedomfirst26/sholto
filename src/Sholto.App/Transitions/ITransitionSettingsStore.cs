using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>The phrase transition's settings, the App's one copy. Publishes <see cref="TransitionSettingsChanged"/> when
/// built and on every change. App thread only.</summary>
public interface ITransitionSettingsStore
{
    TransitionSettings Current { get; }

    /// <summary>False from the phrase line until the transition is over.</summary>
    bool Editable { get; }

    /// <summary>Take the DJ's settings, levels clamped to 0..1. Ignored while locked.</summary>
    void Change(TransitionSettings settings);

    /// <summary>The line is reached: no more changes.</summary>
    void Lock();

    /// <summary>The transition is over: the defaults again, editable.</summary>
    void Reset();
}
