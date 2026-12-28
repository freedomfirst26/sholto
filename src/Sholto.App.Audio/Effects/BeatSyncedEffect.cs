using Sholto.Data.Effects;
using System.Threading;
using Sholto.App.Audio.Decks;

namespace Sholto.App.Audio.Effects;

/// <summary>
/// A deck effect with an on/off switch and a length in beats that follows the deck's tempo: echo, roll, reverb, flanger
/// and filter sweep. Holds that shared control state and its two parameters; the sound is each effect's own.
///
/// Control threads write the switch, <see cref="Beats"/> and the tempo here. A change of length or tempo calls
/// <see cref="OnTimingChanged"/> on the same thread, where the effect works out its timing and publishes it to the audio
/// thread. The audio thread reads only <see cref="IsOn"/>, once per buffer.
/// </summary>
public abstract class BeatSyncedEffect : DeckEffect, ITempoSyncedEffect
{
    /// <summary>Id of the on/off parameter.</summary>
    public const int EnabledParamId = DeckEffectIds.BeatSyncedEnabledParam;

    /// <summary>Id of the length parameter, in beats.</summary>
    public const int BeatsParamId = DeckEffectIds.BeatSyncedBeatsParam;

    private readonly double _minBeats;
    private readonly double _maxBeats;

    private int _enabled; // 0/1, Volatile-accessed (no bool Volatile overload)
    private double _beats;
    private double _bpm = DeckMixer.DefaultBpm;

    /// <summary>Starts off, at <paramref name="defaultBeats"/> and the default tempo. Does not call
    /// <see cref="OnTimingChanged"/>, which may need the effect's own buffers: every effect calls it last in its own
    /// constructor.</summary>
    private protected BeatSyncedEffect(IEffectOutputStage outputStage, double minBeats, double maxBeats, double defaultBeats)
        : base(outputStage,
            new(EnabledParamId, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
            new(BeatsParamId, "Beats", minBeats, maxBeats, defaultBeats, EffectParamCurve.Linear))
    {
        _minBeats = minBeats;
        _maxBeats = maxBeats;
        _beats = defaultBeats;
    }

    /// <summary>The effect's length in beats, clamped to its parameter's range. Any thread.</summary>
    public double Beats
    {
        get => _beats;
        set { _beats = Math.Clamp(value, _minBeats, _maxBeats); OnTimingChanged(); }
    }

    /// <summary>Switch on or off. What off sounds like (a ringing tail, a fade to dry) is the effect's own. Any thread.</summary>
    public void SetEnabled(bool on) => Volatile.Write(ref _enabled, on ? 1 : 0);

    /// <inheritdoc/>
    public void SetTempo(double bpm)
    {
        _bpm = bpm > 0 ? bpm : DeckMixer.DefaultBpm;
        OnTimingChanged();
    }

    /// <summary>The switch. Audio thread: read it once per buffer.</summary>
    private protected bool IsOn => Volatile.Read(ref _enabled) != 0;

    /// <summary>The tempo the effect follows. Control thread.</summary>
    private protected double Bpm => _bpm;

    /// <summary><see cref="Beats"/> at the current tempo, in seconds. Control thread. The order of the operations is part
    /// of the sound: <see cref="Tempo.ITempoMath.BeatsToSamples"/> rounds differently, so the two are not swapped.</summary>
    private protected double LengthSeconds => _beats * 60.0 / _bpm;

    /// <summary>Control thread: the length or the tempo changed. Recompute the timing and publish it with
    /// <see cref="Volatile"/>. Never called by this class's constructor.</summary>
    protected abstract void OnTimingChanged();

    /// <inheritdoc/>
    protected sealed override void SetEffectParam(int paramId, double value)
    {
        switch (paramId)
        {
            case EnabledParamId: SetEnabled(value != 0); break;
            case BeatsParamId: Beats = value; break;
        }
    }

    /// <inheritdoc/>
    protected sealed override void ResetControlTargets() => SetEnabled(false);
}
