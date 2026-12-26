using Sholto.App.Audio.Decks;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Tempo;

/// <summary>
/// Pure tempo-fader model, extracted out of <see cref="Deck"/>. TempoRange is
/// the ± range the fader spans (0.06 = ±6%); TempoPosition is the fader
/// position 0..1 (0.5 = no shift). Effective playback speed =
/// 1 + (TempoPosition - 0.5) * 2 * TempoRange. The half/double BPM correction is
/// not here: it changes the number shown, never the audio.
/// Pioneer convention: position 0.0 = top of fader = slower (negative shift),
/// position 1.0 = bottom = faster — inverted here so "higher position =
/// faster" matches the visual intuition of moving the fader down.
///
/// This class only computes <see cref="PlaybackSpeed"/> and announces changes
/// via <see cref="PlaybackSpeedChanged"/> — it takes no collaborators and
/// pushes nothing anywhere itself. Deciding where that speed goes is
/// arbitration, not tempo: tempo and a platter scratch both ultimately want to
/// drive the same <c>IVarispeedProvider.SetSpeed</c>, last-writer-wins, so
/// something has to decide who wins when — and that job belongs to whoever
/// owns the provider and the scratch state, i.e. <see cref="Deck"/> (see its
/// field doc, and <see cref="Deck.ScratchRate"/> / <see cref="Deck.EndScratch"/>
/// for the hand-back rule: a scratch owns the provider's speed until
/// EndScratch gives it back).
/// </summary>
internal sealed class DeckTempo : IDeckTempo
{
    /// <summary>Raised every time <see cref="PlaybackSpeed"/> changes, carrying
    /// the new value. The owner decides what to do with it (Deck pushes it to
    /// the live varispeed provider, skipping while a scratch is in flight).</summary>
    public event Action<float>? PlaybackSpeedChanged;

    /// <summary>Raised when <see cref="KeyLock"/> changes, carrying the new value; setting the value it
    /// already has raises nothing.</summary>
    public event Action<bool>? KeyLockChanged;

    private double _tempoRange = 0.06;          // ±6% default
    private double _tempoPosition = 0.5;        // centred = unity speed

    /// <inheritdoc/>
    public double TempoRange
    {
        get => _tempoRange;
        set { _tempoRange = Math.Max(0, value); RecomputePlaybackSpeed(); }
    }

    /// <inheritdoc/>
    public double RescaleRange(double range)
    {
        double newRange = Math.Max(0, range);
        double fader = 1.0 + (-1.0 + 2.0 * _tempoPosition) * _tempoRange;
        _tempoRange = newRange;
        if (newRange > 0) _tempoPosition = 0.5 + (fader - 1.0) / (2.0 * newRange);
        RecomputePlaybackSpeed();
        return _tempoPosition;
    }

    /// <inheritdoc/>
    public double TempoPosition
    {
        get => _tempoPosition;
        set { _tempoPosition = Math.Clamp(value, 0, 1); RecomputePlaybackSpeed(); }
    }

    /// <inheritdoc/>
    public float PlaybackSpeed { get; private set; } = 1.0f;

    private bool _keyLock;

    /// <inheritdoc/>
    public bool KeyLock
    {
        get => _keyLock;
        set
        {
            if (_keyLock == value) return;
            _keyLock = value;
            KeyLockChanged?.Invoke(value);
        }
    }

    /// <summary>The most <see cref="KeyShift"/> may be either way.</summary>
    public int MaxKeyShift { get; init; } = new KeyLockOptions().MaxKeyShiftSemitones;

    /// <summary>Raised when <see cref="KeyShift"/> changes, carrying the new value.</summary>
    public event Action<int>? KeyShiftChanged;

    private int _keyShift;

    /// <inheritdoc/>
    public int KeyShift
    {
        get => _keyShift;
        set
        {
            int clamped = Math.Clamp(value, -MaxKeyShift, MaxKeyShift);
            if (_keyShift == clamped) return;
            _keyShift = clamped;
            KeyShiftChanged?.Invoke(clamped);
        }
    }

    /// <summary>Whether the tempo leaves the key alone: Key lock is on, or the key is shifted.</summary>
    public bool HoldsKey => _keyLock || _keyShift != 0;

    private void RecomputePlaybackSpeed()
    {
        // Top of fader (pos=0) → slowdown, bottom (pos=1) → speedup.
        // (-1 + 2 * pos) maps 0..1 → -1..+1, then scaled by range.
        PlaybackSpeed = (float)(1.0 + (-1.0 + 2.0 * _tempoPosition) * _tempoRange);
        PlaybackSpeedChanged?.Invoke(PlaybackSpeed);
    }
}
