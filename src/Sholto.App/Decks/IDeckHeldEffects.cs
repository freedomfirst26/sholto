namespace Sholto.App.Decks;

public interface IDeckHeldEffects
{
    event Action<DeckChange>? Changed;

    bool RollActive { get; set; }

    bool CrushActive { get; set; }

    bool TransActive { get; set; }

    bool EchoActive { get; set; }

    bool IsPadEffectActive(string effectId);

    void SetPadEffectActive(string effectId, bool on);

    void PublishCurrent();

    void ResetForNewTrack();
}
