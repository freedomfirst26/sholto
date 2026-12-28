using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;

namespace Sholto.App.Audio.Decks;

/// <summary>
/// A deck's gain and cue routing: fader volume, master-path gain, and PFL cue.
/// The DSP chain (EQ / filter / echo) lives on <see cref="IDeckEffects"/>
/// instead — this port is exactly the subset the engine's mix
/// needs. See
/// <see cref="DeckMixer"/> for the implementation moved out of <c>Deck</c>.
/// </summary>
public interface IDeckMixer
{
    /// <summary>Linear gain [0..1]. Applied to the master path (channel ×
    /// crossfade) — sent to the engine as
    /// <see cref="Deck.MasterGain"/>.</summary>
    float Volume { get; set; }

    /// <summary>Master-path gain (channel × crossfade), as the engine
    /// has it.</summary>
    float MasterGain { get; }

    /// <summary>PFL cue selection — true if this deck is summed into the
    /// headphone (ch3-4) mix at full level, pre-fader.</summary>
    bool CueActive { get; set; }

    /// <summary>Fires when cue membership changes.</summary>
    event Action<bool>? CueChanged;

    /// <summary>The largest post-fader peak (linear) the audio thread has reported since the last call, then forgets it.
    /// Control thread; lock-free.</summary>
    float TakePostFaderPeak();

    /// <summary>Flip <see cref="CueActive"/>.</summary>
    void ToggleCue();
}
