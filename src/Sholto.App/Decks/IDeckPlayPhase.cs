using Sholto.Data.Decks;

namespace Sholto.App.Decks;

/// <summary>A deck's transport phase (stopped, playing, ending) and the end-of-track flash, derived from the
/// play flag and the play position. Raises <see cref="Changed"/> for each change and publishes the phase on
/// the bus. Runs on the app thread; <see cref="PlayPosition"/> and <see cref="UpdateFlash"/> are on the
/// per-frame tick and must not allocate.</summary>
public interface IDeckPlayPhase
{
    event Action<DeckChange>? Changed;

    bool IsPlaying { get; set; }

    PlayPhase PlayState { get; }

    /// <summary>PLAY was pressed for a track that has not landed yet. Published as <see cref="DeckPlayWaitingChanged"/>, which
    /// blinks with the same period as the end-of-track flash.</summary>
    bool Waiting { get; set; }

    bool EndFlashOn { get; }

    double PlayPosition { get; set; }

    /// <summary>Advance the end-of-track flash and the waiting blink from the frame clock. Allocation-free.</summary>
    void UpdateFlash();

    /// <summary>Publish the current phase, and whether the deck waits, so a subscriber that joins later is replayed it.</summary>
    void PublishCurrent();
}
