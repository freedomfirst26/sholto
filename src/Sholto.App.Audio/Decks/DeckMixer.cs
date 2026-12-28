using Sholto.App.Analysis;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Playback;
using Sholto.Data.Effects;

namespace Sholto.App.Audio.Decks;

/// <summary>
/// Post-mix output controls, extracted out of <see cref="Deck"/>: fader
/// volume/master-path gain and PFL cue (<see cref="IDeckMixer"/>), plus the
/// post-mix DSP chain — EQ, filter, echo (<see cref="IDeckEffects"/>). Same
/// class implementing both ports for now; the interfaces are split (see each
/// port's doc for why) but the underlying state has always lived together here
/// and splitting the class isn't needed to get the seam right.
///
/// The chain itself is behind <see cref="IDeckPlayback"/> and only exists once
/// the playback has its output (<see cref="IDeckPlayback.EffectsAttached"/>).
/// Every SetEq/SetFilter/SetEcho call before that is a no-op; the EQ knobs are
/// kept and put on the chain once it exists.
///
/// <see cref="_analysis"/> (for the echo's beat-synced tempo) and
/// <see cref="_playbackSpeed"/> (the live tempo-fader multiplier the echo's
/// delay time must track) are both owned by Deck / a sibling component
/// (<c>DeckTempo</c>), so they're handed in as narrow accessor
/// delegates rather than via a back-reference to Deck.</summary>
internal sealed class DeckMixer : IDeckMixer, IDeckEffects
{
    /// <summary>Assumed BPM before analysis has landed (or if analysis never
    /// reports one). Shared with <see cref="EchoEffect"/> and
    /// <see cref="BeatRepeatEffect"/> so a pre-analysis echo and a
    /// pre-analysis roll agree on tempo.</summary>
    internal const double DefaultBpm = 128.0;

    private readonly IDeckPlayback _playback;
    private readonly Func<TrackAnalysis> _analysis;
    private readonly Func<float> _playbackSpeed;
    // Whether the chain has an echo: without one a press does not count as on.
    private bool _hasEcho;

    public DeckMixer(IDeckPlayback playback, Func<TrackAnalysis> analysis, Func<float> playbackSpeed)
    {
        _playback = playback;
        _analysis = analysis;
        _playbackSpeed = playbackSpeed;
        _playback.EffectsAttached += OnEffectsAttached;
        if (_playback.Effects.Count > 0) OnEffectsAttached();
    }

    /// <summary>The chain exists now: put on it what was set before it did.</summary>
    private void OnEffectsAttached()
    {
        for (int band = 0; band < _eqKnob.Length; band++) ApplyEq(band);
        _hasEcho = _playback.Effects.Any(e => e.EffectId == DeckEffectIds.Echo);
        PushGrid();
    }

    /// <summary>Hand the beat-gate the grid's first downbeat and beat period (source time), so its
    /// chops stay on the beat. Control thread; called on attach and on every analysis/grid update.</summary>
    private void PushGrid()
    {
        var basic = _analysis().Basic;
        if (basic is null || basic.Bpm <= 0 || basic.DownbeatTimes.Length == 0) _playback.SetGrid(null, 0);
        else _playback.SetGrid(basic.DownbeatTimes[0], 60.0 / basic.Bpm);
    }

    private float _volume = 1.0f;
    /// <inheritdoc/>
    public float Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0f, 1f);
            ApplyDeckGain();
        }
    }

    /// <summary>Apply Volume to the master-path gain. (Stem-level mute is
    /// handled inside the data provider; the SoundPlayer itself stays at
    /// unity — see SoundFlowDeckPlayback — so the
    /// headphone cue mix is genuinely pre-fader.)</summary>
    private void ApplyDeckGain()
    {
        _masterGain = _volume;
        _playback.SetMasterGain(_volume);
    }

    // Master-path gain (channel × crossfade); the playback holds the copy the audio thread reads.
    private float _masterGain = 1.0f;
    /// <inheritdoc/>
    public float MasterGain => _masterGain;

    /// <inheritdoc/>
    public float TakePostFaderPeak() => _playback.TakePostFaderPeak();

    // PFL cue selection — toggled by the deck CUE button. When true this deck is
    // summed into the headphone (ch3-4) mix at full level, pre-fader.
    private bool _cueActive;
    /// <inheritdoc/>
    public event Action<bool>? CueChanged;
    /// <inheritdoc/>
    public bool CueActive
    {
        get => _cueActive;
        set { if (_cueActive == value) return; _cueActive = value; _playback.SetCue(value); CueChanged?.Invoke(value); }
    }
    /// <inheritdoc/>
    public void ToggleCue() => CueActive = !CueActive;

    // Per band: the DJ's knob (0..1, 0.5 flat), kept so a knob turned before the chain exists is on it once it does.
    private readonly double[] _eqKnob = { 0.5, 0.5, 0.5 };

    /// <inheritdoc/>
    public void SetEq(int band, double value)
    {
        if ((uint)band >= (uint)_eqKnob.Length) return;
        _eqKnob[band] = Math.Clamp(value, 0.0, 1.0);
        ApplyEq(band);
    }

    /// <summary>Isolator gain: knob 0 → mute, 0.5 → unity (1.0), 1 → +6 dB (2.0). Linear on purpose, so
    /// the centre detent reads as flat. Nothing reaches the audio before the chain exists.</summary>
    private void ApplyEq(int band) => _playback.SetEffectParam(DeckEffectIds.Eq, band, (float)(_eqKnob[band] * 2.0));

    /// <inheritdoc/>
    public void SetFilter(double position)
        => _playback.SetEffectParam(DeckEffectIds.ColorFilter, 0, (float)Math.Clamp(position, 0.0, 1.0));

    /// <inheritdoc/>
    public bool EchoActive { get; private set; }

    /// <inheritdoc/>
    public void SetEcho(bool on)
    {
        if (!_hasEcho) return;
        // Marked on before the tempo is pushed: PushTempo skips an echo that is off, and the echo must have the deck's tempo
        // before it is heard, not keep the 128 default (or the last track's) until something else changes.
        EchoActive = on;
        if (on) PushTempo();
        _playback.SetEffectParam(DeckEffectIds.Echo, DeckEffectIds.BeatSyncedEnabledParam, on ? 1 : 0);
    }

    /// <summary>Re-derive the effective BPM (source analysis BPM × live
    /// playback speed — 128 default if analysis hasn't landed yet) and push
    /// it to every tempo-consuming effect. The echo is pushed only while
    /// <see cref="EchoActive"/>, so a tempo change never moves the read cursor under
    /// a tail that is ringing out; <see cref="SetEcho"/> pushes it on every press. Every other tempo target in
    /// <see cref="_tempoTargets"/> is pushed
    /// unconditionally: unlike the echo it has no persistent "engaged" state
    /// worth gating on (the roll is only ever live for the instant a pad is held),
    /// and recomputing its period is cheap — see
    /// <see cref="BeatRepeatEffect.SetTempo"/> — so pushing it while
    /// disengaged is harmless and keeps it ready for the next press. Called
    /// from <see cref="SetEcho"/> on the on-transition, and again from
    /// <see cref="OnPlaybackSpeedChanged"/> / <see cref="OnAnalysisUpdated"/>
    /// so every target keeps tracking tempo/BPM changes live — see those
    /// methods' docs for why both are needed. Runs on the control thread;
    /// no allocation and no locks.</summary>
    private void PushTempo()
    {
        double bpm = _analysis().Basic?.Bpm ?? DefaultBpm;
        double effectiveBpm = bpm * _playbackSpeed();

        _playback.SetEffectTempo(effectiveBpm, includeEcho: EchoActive);
    }

    /// <summary>Deck forwards <c>DeckTempo.PlaybackSpeedChanged</c> here (see
    /// Deck's constructor) so a live tempo-fader move re-derives
    /// every tempo target's delay instead of leaving it pinned to whatever
    /// speed was in effect when it last picked up a tempo.</summary>
    internal void OnPlaybackSpeedChanged(float speed)
    {
        _ = speed; // current speed is read fresh via _playbackSpeed()
        _playback.SetTempoSpeed(_playbackSpeed());
        PushTempo();
    }

    /// <summary>Deck forwards its <c>AnalysisUpdated</c> event here so a BPM
    /// that lands after a tempo target was already engaged (analysis takes
    /// seconds; engaging one before BasicAnalysis completes pins it to the
    /// 128 default otherwise) gets picked up instead of staying stale for the
    /// rest of the track.</summary>
    internal void OnAnalysisUpdated()
    {
        PushTempo();
        PushGrid();
    }

    /// <inheritdoc/>
    public void ResetEcho()
    {
        _playback.ResetEffect(DeckEffectIds.Echo);
        EchoActive = false;
    }

    /// <summary>Request an audio-thread reset of every <see cref="DeckEffect"/>
    /// in the chain (EQ, filter, echo, roll) and mark the echo inactive. The
    /// flush happens on the audio thread after a ~5 ms fade. No-op before
    /// the chain exists.</summary>
    internal void ResetEffects()
    {
        _playback.ResetEffect(null);
        EchoActive = false;
    }

    /// <inheritdoc/>
    public IReadOnlyList<IDeckEffectInfo> Effects => _playback.Effects;

    /// <inheritdoc/>
    public void SetParam(string effectId, int paramId, double value) =>
        // Same tolerance as SetEq/SetFilter/SetEcho above: silently a no-op
        // before the chain exists, and for an unknown effect id.
        _playback.SetEffectParam(effectId, paramId, value);
}
