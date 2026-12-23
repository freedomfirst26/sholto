using Sholto.App.Audio.Decks;

namespace Sholto.App.Audio.Effects;

/// <summary>A deck effect whose timing follows the deck's tempo. <see cref="DeckMixer"/> pushes the effective BPM
/// (analysis BPM × playback speed) to every one in the chain on every tempo move and on every analysis update (the pad echo only while it is engaged).
/// Control thread; must not allocate.</summary>
public interface ITempoSyncedEffect
{
    /// <summary>The deck's effective tempo, in beats per minute. A value of 0 or below means "unknown".</summary>
    void SetTempo(double bpm);
}
