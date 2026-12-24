namespace Sholto.App.Transitions;

/// <summary>Notices the DJ's hands on either deck's mix while a transition holds it.</summary>
public interface ITransitionTouchWatcher
{
    /// <summary>Remember both decks' EQ knobs, stem mutes and levels, and channel x crossfade gain as they are now.</summary>
    void Baseline();

    /// <summary>What has moved further than <see cref="TransitionOptions.TouchDeadZone"/> since then. Allocates nothing.</summary>
    TransitionTouches Poll(int deck);
}
