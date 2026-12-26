using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Tempo;
using Sholto.Data.Logging;

namespace Sholto.App.Decks;

/// <summary>One deck's tempo: BPM multiplier, tempo fader and range, magnet-adjusted flag.</summary>
public sealed class DeckTempoControl(ITrackLoading loading, IDeckTempo tempo, ILog log) : IDeckTempoControl
{
    // Rekordbox-style tempo-range stops: +-6 -> +-10 -> +-16 -> WIDE (+-100). The fader keeps its physical
    // position; SetTempoRange keeps the playback speed and arms soft takeover instead of letting the speed jump.
    private readonly double[] _tempoRangeStops = [0.06, 0.10, 0.16, 1.00];

    private readonly ITrackLoading _loading = loading;
    private readonly IDeckTempo _tempo = tempo;

    /// <summary>Smaller than any audible tempo error (1e-4 BPM is about 0.04 ms a minute at 128 BPM).</summary>
    private const double MatchDeadZoneBpm = 1e-4;
    private readonly ILog _log = log;

    private double _bpmMultiplier = 1.0;
    private bool _wasMagnetAdjusted;

    // Soft takeover after a magnet match or a chosen BPM. The fader is read MSB-only (128 steps), so one step is 1/127.
    private const double PickupTolerance = 1.0 / 127;
    private bool _pickupPending;
    private double _magnetPosition;
    private double _lastPhysicalPosition = double.NaN;

    public event Action<DeckChange>? Changed;
    public event Action<double>? BpmMultiplierChosen;
    public event Action<bool>? KeyLockChosen;

    public double PhysicalTempoPosition => _lastPhysicalPosition;

    public double SourceBpm => _loading.Analysis.Basic?.Bpm ?? 0;

    /// <summary>The user's half/double correction of the analysed BPM. It changes the number only: the audio keeps its
    /// speed and the beat grid keeps its beats.</summary>
    public double BpmMultiplier
    {
        get => _bpmMultiplier;
        private set
        {
            if (Math.Abs(_bpmMultiplier - value) < 0.0001) return;
            _bpmMultiplier = value;
            Changed?.Invoke(DeckChange.BpmMultiplier);
        }
    }

    private void SetMultiplierAndPersist(double newValue)
    {
        BpmMultiplier = newValue;
        BpmMultiplierChosen?.Invoke(newValue);
    }

    /// <summary>One-click flip-flop. If already overridden, returns to original (multiplier = 1). If at
    /// original, picks the most-likely correction: high BPM halves, low BPM doubles.</summary>
    public void ToggleBpmOverride()
    {
        if (Math.Abs(BpmMultiplier - 1.0) > 0.001)
        {
            SetMultiplierAndPersist(1.0);
            return;
        }
        // At unity. Pick a direction from the source BPM the analyser found. A threshold of 120 catches the
        // common cases: anything >= 120 was likely doubled by madmom and gets halved; anything < 120 gets
        // doubled.
        SetMultiplierAndPersist(SourceBpm >= 120 ? 0.5 : 2.0);
    }

    public void HalveBpm() => SetMultiplierAndPersist(BpmMultiplier * 0.5);
    public void DoubleBpm() => SetMultiplierAndPersist(BpmMultiplier * 2.0);
    public void ResetBpmMultiplier() => SetMultiplierAndPersist(1.0);

    /// <summary>Apply a multiplier that came from disk, not the user, so <see cref="BpmMultiplierChosen"/>
    /// does not fire.</summary>
    public void RestoreMultiplier(double multiplier)
    {
        _bpmMultiplier = multiplier;
        Changed?.Invoke(DeckChange.BpmMultiplier);
    }

    /// <summary>A new track, or none: no magnet touched it. The tempo itself survives a load, so soft takeover does too.</summary>
    public void ClearMagnet() => WasMagnetAdjusted = false;

    public double GridBpm => SourceBpm * _tempo.PlaybackSpeed;

    /// <summary>The BPM the deck shows: <see cref="GridBpm"/> x the half/double correction.</summary>
    public double EffectiveBpm => GridBpm * _bpmMultiplier;

    /// <summary>True only when the tempo FADER has moved off-centre. The half/double override doesn't
    /// trigger this: it is a correction to the analysed source, not a live performance shift.</summary>
    public bool IsTempoShifted => Math.Abs(_tempo.PlaybackSpeed - 1.0) > 0.002;

    /// <summary>True when the magnet snap retuned this deck's tempo to match its partner. Stays true until
    /// the user touches their tempo fader or a new track loads.</summary>
    public bool WasMagnetAdjusted
    {
        get => _wasMagnetAdjusted;
        private set
        {
            if (_wasMagnetAdjusted == value) return;
            _wasMagnetAdjusted = value;
            Changed?.Invoke(DeckChange.MagnetAdjusted);
        }
    }

    /// <summary>Adjust this deck's tempo fader so its <see cref="EffectiveBpm"/> matches
    /// <paramref name="targetBpm"/>. Used by magnet-snap: once two decks phase-align, locking their
    /// effective BPMs is what keeps them locked. If the required shift falls outside the tempo range,
    /// clamps to the edge of the fader range and gets as close as possible. Returns false on inputs that
    /// don't make sense (target &lt;= 0, no source BPM, no pitch range configured).</summary>
    public bool MatchEffectiveBpm(double targetBpm)
    {
        if (targetBpm <= 0) return false;
        double current = EffectiveBpm;
        if (current <= 0) return false;

        // Already at the target (within display precision): no shift needed and no chip-pop. The magnet
        // glyph already told the user they're locked; popping the OriginalBpm side chip here would be a
        // lie since the deck wasn't actually retuned.
        if (Math.Abs(targetBpm - current) < MatchDeadZoneBpm) return false;

        if (!MoveTempoTo(targetBpm, current)) return false;
        // Flag this as a magnet-driven adjustment so the OriginalBpm chip pops out even though the actual
        // shift may be far below IsTempoShifted's 0.2 % threshold (a 176.5 -> 176.6 lock is only 0.06 %).
        WasMagnetAdjusted = true;
        return true;
    }

    public bool SetEffectiveBpm(double bpm)
    {
        double current = EffectiveBpm;
        if (bpm <= 0 || current <= 0 || _tempo.TempoRange <= 0) return false;
        // Already there: nothing moves, so the fader keeps whatever hold it has.
        if (Math.Abs(bpm - current) >= MatchDeadZoneBpm && !MoveTempoTo(bpm, current)) return false;
        WasMagnetAdjusted = false;
        return true;
    }

    /// <summary>Moves the tempo from <paramref name="current"/> to <paramref name="targetBpm"/>, or as near as the range allows,
    /// and arms soft takeover there. The physical fader has not moved, so its last reading is left alone. False with no range.</summary>
    private bool MoveTempoTo(double targetBpm, double current)
    {
        // EffectiveBpm scales linearly with PlaybackSpeed, so the ratio is what we need.
        double desiredFader = _tempo.PlaybackSpeed * (targetBpm / current);

        double range = _tempo.TempoRange;
        if (range <= 0) return false;

        // PlaybackSpeed fader = 1 + (-1 + 2*pos) * range  =>  pos = 0.5 + (fader-1)/(2*range).
        double pos = 0.5 + (desiredFader - 1.0) / (2.0 * range);
        _magnetPosition = Math.Clamp(pos, 0.0, 1.0);
        ApplyTempoPosition(_magnetPosition);
        _pickupPending = true;
        return true;
    }

    /// <summary>Forward the FLX-4 tempo fader to the player. Position 0..1, 0.5 = unity. User-driven: also
    /// clears the magnet-adjusted flag, since reaching the matched position means "I'm taking control back."
    /// After a magnet match or a chosen BPM the physical fader is somewhere else than the deck's tempo, so the move is
    /// ignored (soft takeover) until the fader reaches or crosses that tempo's position.</summary>
    public void SetTempoPosition(double pos)
    {
        double previous = _lastPhysicalPosition;
        _lastPhysicalPosition = pos;
        if (_pickupPending)
        {
            bool reached = Math.Abs(pos - _magnetPosition) <= PickupTolerance;
            bool crossed = !double.IsNaN(previous) && (previous - _magnetPosition) * (pos - _magnetPosition) <= 0;
            if (!reached && !crossed) return;
            _pickupPending = false;
        }
        ApplyTempoPosition(pos);
        WasMagnetAdjusted = false;
    }

    /// <summary>Internal tempo-fader write that doesn't touch the magnet flag, so
    /// <see cref="MatchEffectiveBpm"/> can set <see cref="WasMagnetAdjusted"/> itself.</summary>
    private void ApplyTempoPosition(double pos)
    {
        _tempo.TempoPosition = pos;
        Changed?.Invoke(DeckChange.Tempo);
    }

    /// <summary>Change the fader's span without changing the tempo: the playing pitch (and a Magnalock) is kept
    /// exactly, even if it lies outside the new range. The fader no longer sits at that pitch, so soft takeover is
    /// armed: it ignores the fader until it reaches or crosses the position that pitch has in the new range (the end
    /// of travel, if the pitch is out of range).</summary>
    public void SetTempoRange(double range)
    {
        double before = _tempo.TempoPosition;
        double position = _tempo.RescaleRange(range);
        double target = Math.Clamp(position, 0.0, 1.0);
        if (_pickupPending)
            _magnetPosition = target;
        else if (Math.Abs(position - before) > PickupTolerance)
        {
            _pickupPending = true;
            _magnetPosition = target;
        }
        Changed?.Invoke(DeckChange.TempoRange);
    }

    public void CycleTempoRange()
    {
        double current = _tempo.TempoRange;
        int idx = 0;
        for (int i = 0; i < _tempoRangeStops.Length; i++)
            if (Math.Abs(_tempoRangeStops[i] - current) < 1e-6) { idx = i; break; }
        double next = _tempoRangeStops[(idx + 1) % _tempoRangeStops.Length];
        SetTempoRange(next);
        _log.Info($"tempo range -> {(next >= 0.99 ? "WIDE" : $"+-{next * 100:F0}%")}");
    }

    // ---- Key lock ------------------------------------------------------------------------------

    public bool KeyLock => _tempo.KeyLock;

    public void SetKeyLock(bool on)
    {
        if (!ApplyKeyLock(on)) return;
        _log.Info($"key lock -> {(on ? "on" : "off")}");
        KeyLockChosen?.Invoke(on);
    }

    public void ToggleKeyLock() => SetKeyLock(!_tempo.KeyLock);

    public void RestoreKeyLock(bool on) => ApplyKeyLock(on);

    // ---- Key shift -----------------------------------------------------------------------------

    public int KeyShift => _tempo.KeyShift;

    public void ShiftKey(int semitones) => ApplyKeyShift(_tempo.KeyShift + semitones);

    public void ResetKeyShift() => ApplyKeyShift(0);

    private void ApplyKeyShift(int semitones)
    {
        int before = _tempo.KeyShift;
        _tempo.KeyShift = semitones;
        if (_tempo.KeyShift == before) return;
        _log.Info($"key shift -> {_tempo.KeyShift:+0;-0;0}");
        Changed?.Invoke(DeckChange.KeyShift);
    }

    /// <summary>Writes the tempo model and raises <see cref="DeckChange.KeyLock"/>; false when it was already so.</summary>
    private bool ApplyKeyLock(bool on)
    {
        if (_tempo.KeyLock == on) return false;
        _tempo.KeyLock = on;
        Changed?.Invoke(DeckChange.KeyLock);
        return true;
    }
}
