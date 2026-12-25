namespace Sholto.App.Decks.Previews;

/// <summary>Which held button is playing a stopped deck: CUE, one hot-cue pad, or none. There is one per deck, so two buttons can
/// never both believe the playhead is theirs. A new preview takes it over; a release acts only if it still owns it.</summary>
public interface IDeckPreview
{
    /// <summary>A held button is playing the deck.</summary>
    bool IsOn { get; }

    /// <summary>CUE is the button.</summary>
    bool IsCue { get; }

    /// <summary>That hot-cue pad is the button.</summary>
    bool IsPad(int pad);

    /// <summary>CUE plays the deck while it is held.</summary>
    void TakeForCue();

    /// <summary>A hot-cue pad plays the deck while it is held.</summary>
    void TakeForPad(int pad);

    /// <summary>No button holds the deck any more: it plays on, or was stopped, for another reason.</summary>
    void End();

    /// <summary>PLAY was pressed: a preview in progress ends without stopping the deck, which plays on after the button is let go.
    /// True when there was one, so PLAY does nothing else.</summary>
    bool Latch();
}
