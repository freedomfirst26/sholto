using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tempo;

/// <summary>
/// Implemented by the in-memory data providers that support vinyl-style
/// varispeed reads (<see cref="StemMixDataProvider"/> and
/// <see cref="ScratchDataProvider"/>). Lets <see cref="Deck"/> drive either
/// one through a single reference — from the tempo fader (positive, narrow
/// range) or from a platter scratch (any sign, any magnitude) — without
/// caring which concrete provider is currently backing the SoundPlayer.
/// </summary>
public interface IVarispeedProvider
{
    /// <summary>
    /// Set the playback rate as a signed multiple of unity (1.0 = normal
    /// forward speed, 0 = held/frozen, negative = reverse). Lock-free — the
    /// audio thread reads the value once per buffer, so this is safe to call
    /// from the UI/MIDI thread at any rate.
    /// </summary>
    void SetSpeed(float speed);

    /// <summary>
    /// Turn Key lock on or off: when on, a speed other than unity keeps the
    /// track's key (time-stretched) instead of shifting pitch like vinyl.
    /// Lock-free and safe from any thread, like <see cref="SetSpeed"/>.
    /// </summary>
    void SetKeyLock(bool on);

    /// <summary>
    /// Play this many semitones above (or below) the track's own key, at any
    /// speed. Heard only while Key lock is on (<see cref="SetKeyLock"/>): a
    /// scratch turns that off and so plays as plain vinyl. 0 is the track's own
    /// key. Lock-free and safe from any thread.
    /// </summary>
    void SetKeyShift(int semitones);
}
