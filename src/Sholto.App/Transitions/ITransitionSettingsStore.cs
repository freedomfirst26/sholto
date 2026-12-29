using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>The phrase transition's settings, the App's one copy. Publishes <see cref="TransitionSettingsChanged"/> when
/// built and on every change. App thread only.</summary>
public interface ITransitionSettingsStore
{
    TransitionSettings Current { get; }

    /// <summary>False from the phrase line until the transition is over.</summary>
    bool Editable { get; }

    /// <summary>Take the DJ's settings. Ignored while locked.</summary>
    void Change(TransitionSettings settings);

    /// <summary>A set list's join is queued: its length and stems, unless the DJ has changed the settings already. Until the
    /// transition is over they are also what the editor's Reset goes back to. Ignored while locked.</summary>
    void Plan(TransitionSettings settings);

    /// <summary>The line is reached: no more changes.</summary>
    void Lock();

    /// <summary>The transition is over: the defaults again, editable.</summary>
    void Reset();
}
