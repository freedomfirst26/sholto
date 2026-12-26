namespace Sholto.App.Decks;

/// <summary>One deck's tempo: the half/double BPM multiplier, the tempo fader and its range, and whether the
/// magnet snap retuned it. Raises <see cref="Changed"/> with <see cref="DeckChange.BpmMultiplier"/>,
/// <see cref="DeckChange.Tempo"/>, <see cref="DeckChange.TempoRange"/> or
/// <see cref="DeckChange.MagnetAdjusted"/> or <see cref="DeckChange.KeyLock"/>.</summary>
public interface IDeckTempoControl
{
    event Action<DeckChange>? Changed;

    /// <summary>Raised when the user chose a multiplier (toggle, halve, double, reset), with the new value,
    /// so the owner can persist it. Not raised by <see cref="RestoreMultiplier"/>.</summary>
    event Action<double>? BpmMultiplierChosen;

    /// <summary>Raised when the user turned Key lock on or off (set or toggle), with the new value, so the owner
    /// can remember it for this deck. Not raised by <see cref="RestoreKeyLock"/> or when nothing changed.</summary>
    event Action<bool>? KeyLockChosen;

    double SourceBpm { get; }

    /// <summary>The user's half/double correction of the analysed BPM: changes the number shown, not the audio.</summary>
    double BpmMultiplier { get; }

    /// <summary>How fast the beat grid's beats go by: source BPM x current playback speed. The half/double correction leaves
    /// the grid as it is, so anything that turns grid beats into time uses this, not <see cref="EffectiveBpm"/>.</summary>
    double GridBpm { get; }

    /// <summary>The BPM the deck shows: source BPM x half/double correction x current playback speed.</summary>
    double EffectiveBpm { get; }

    /// <summary>True only when the tempo FADER has moved off-centre.</summary>
    bool IsTempoShifted { get; }

    /// <summary>True when the magnet snap retuned this deck's tempo to match its partner.</summary>
    bool WasMagnetAdjusted { get; }

    void ToggleBpmOverride();
    void HalveBpm();
    void DoubleBpm();
    void ResetBpmMultiplier();

    /// <summary>Apply a multiplier that came from disk, not the user: raises
    /// <see cref="DeckChange.BpmMultiplier"/> even when unchanged, but does not raise
    /// <see cref="BpmMultiplierChosen"/>.</summary>
    void RestoreMultiplier(double multiplier);

    void ClearMagnet();

    bool MatchEffectiveBpm(double targetBpm);

    /// <summary>Play at <paramref name="bpm"/>, a tempo chosen on purpose, wherever the physical fader is. Clamped to the tempo
    /// range; arms soft takeover at the new position and clears <see cref="WasMagnetAdjusted"/>. True when the deck was already
    /// at that BPM (soft takeover is then left as it was); false with no analysed tempo or no range.</summary>
    bool SetEffectiveBpm(double bpm);

    /// <summary>Where the physical tempo fader last was (0..1), even while soft takeover ignored it; NaN until it has moved.</summary>
    double PhysicalTempoPosition { get; }
    void SetTempoPosition(double pos);
    void SetTempoRange(double range);
    void CycleTempoRange();

    /// <summary>Key lock: when on, the tempo fader and sync change speed without changing the key. Read straight
    /// from the deck's tempo model, so the deck's own default shows.</summary>
    bool KeyLock { get; }

    /// <summary>The user turns Key lock on or off. Raises <see cref="DeckChange.KeyLock"/> and
    /// <see cref="KeyLockChosen"/> only when the value changes.</summary>
    void SetKeyLock(bool on);

    /// <summary>The user flips Key lock. Always a change, so always raises both.</summary>
    void ToggleKeyLock();

    /// <summary>Apply a Key lock state that came from disk, not the user: raises <see cref="DeckChange.KeyLock"/>
    /// when the value changes, never <see cref="KeyLockChosen"/>.</summary>
    void RestoreKeyLock(bool on);

    /// <summary>Semitones above or below the track's own key; 0 is its own.</summary>
    int KeyShift { get; }

    /// <summary>Moves the key by this many semitones, up to the deck's limit. Raises <see cref="DeckChange.KeyShift"/>
    /// when it changes.</summary>
    void ShiftKey(int semitones);

    /// <summary>Back to the track's own key.</summary>
    void ResetKeyShift();
}
