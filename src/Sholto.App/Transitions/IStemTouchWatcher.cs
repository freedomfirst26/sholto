namespace Sholto.App.Transitions;

/// <summary>Notices the DJ's hands on a deck's stems while a transition moves them.</summary>
public interface IStemTouchWatcher
{
    /// <summary>The stem's switch and level as they are now count as untouched.</summary>
    void Accept(int deck, int group);

    /// <summary>Its switch flipped, or its level moved further than <see cref="TransitionOptions.TouchDeadZone"/>, since the
    /// last <see cref="Accept"/>. Allocates nothing.</summary>
    bool Moved(int deck, int group);
}
