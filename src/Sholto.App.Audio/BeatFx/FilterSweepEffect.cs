using System.Threading;
using SoundFlow.Structs;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.Data.Effects;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.BeatFx;

/// <summary>
/// The Beat FX Filter: a resonant low-pass (a TPT state-variable filter) whose cutoff a raised-cosine LFO sweeps from
/// <see cref="BeatFxRackOptions.FilterMaxHz"/> down to <see cref="BeatFxRackOptions.FilterMinHz"/> and back, evenly on a
/// log-frequency scale. One cycle lasts <see cref="Beats"/> beats at the deck's tempo and starts at the top each time the
/// filter is switched on. Its <see cref="EffectId"/> is "filtersweep" because "filter" is the COLOR filter; the Beat FX
/// catalogue still calls it "filter".
///
/// Switching on or off ramps between the dry and the filtered sound linearly over 5 ms; once fully off, the output is
/// exactly the input.
///
/// Lock-free like <see cref="EchoEffect"/>: control threads publish the LFO step with <see cref="Volatile"/>. The
/// coefficients are recomputed every <c>CoefficientFrames</c> frames on the audio thread, from fields set in the
/// constructor; nothing allocates.
/// </summary>
public sealed class FilterSweepEffect : DeckEffect, ITempoSyncedEffect
{
    /// <inheritdoc/>
    public override string EffectId => DeckEffectIds.FilterSweep;

    /// <summary>Id of the on/off parameter.</summary>
    public const int EnabledParamId = 0;

    /// <summary>Id of the sweep-period parameter, in beats.</summary>
    public const int BeatsParamId = 1;

    private const double MinBeats = 1, MaxBeats = 32, DefaultBeats = 8;

    // Declick guard, not a DJ-tunable value (matches EffectOutputStage's 5 ms ramp).
    private const double RampSeconds = 0.005;

    // How often the cutoff moves, in frames: under 1 ms at 48 kHz, far finer than any audible zipper on a beat-long sweep.
    private const int CoefficientFrames = 16;

    // Keeps the cutoff under Nyquist, where tan() blows up.
    private const double MaxCutoffFraction = 0.45;

    private readonly EffectParam[] _paramTable;
    private readonly int _sampleRate;
    private readonly int _channels;
    private readonly float[] _ic1;
    private readonly float[] _ic2;
    private readonly double _k;
    private readonly double _logMin;
    private readonly double _logSpan;
    private readonly float _rampStep;

    private int _enabled; // 0/1, Volatile-accessed
    private double _beats = DefaultBeats;
    private double _bpm = DeckMixer.DefaultBpm;
    private double _phaseStep; // LFO cycles per frame, Volatile-accessed

    // Audio-thread-only.
    private double _phase;
    private float _wet;
    private bool _wasOn;
    private int _coefCountdown;
    private float _a1, _a2, _a3;

    internal FilterSweepEffect(SfEngine engine, AudioFormat format, IEffectOutputStage outputStage, BeatFxRackOptions options)
        : base(outputStage)
    {
        _ = engine; // kept for parity with the other chain effects
        _paramTable =
        [
            new(EnabledParamId, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
            new(BeatsParamId, "Beats", MinBeats, MaxBeats, DefaultBeats, EffectParamCurve.Linear),
            MixParam,
        ];
        _sampleRate = format.SampleRate;
        _channels = Math.Max(1, format.Channels);
        _ic1 = new float[_channels];
        _ic2 = new float[_channels];
        _k = 1.0 / Math.Max(0.1, options.FilterResonance);
        double top = Math.Min(options.FilterMaxHz, _sampleRate * MaxCutoffFraction);
        double bottom = Math.Clamp(options.FilterMinHz, 1.0, top);
        _logMin = Math.Log(bottom);
        _logSpan = Math.Log(top) - _logMin;
        _rampStep = 1f / Math.Max(1, (int)Math.Round(RampSeconds * _sampleRate));
        RecomputePeriod();
    }

    /// <inheritdoc/>
    public override ReadOnlySpan<EffectParam> Params => _paramTable;

    /// <summary>Sweep period in beats, clamped to 1..32. Any thread.</summary>
    public double Beats
    {
        get => _beats;
        set { _beats = Math.Clamp(value, MinBeats, MaxBeats); RecomputePeriod(); }
    }

    /// <summary>The sweep period now, in seconds.</summary>
    public double PeriodSeconds => _beats * 60.0 / _bpm;

    /// <summary>Sweep (on) or pass the sound through (off). Any thread.</summary>
    public void SetEnabled(bool on) => Volatile.Write(ref _enabled, on ? 1 : 0);

    /// <inheritdoc/>
    public void SetTempo(double bpm)
    {
        _bpm = bpm > 0 ? bpm : DeckMixer.DefaultBpm;
        RecomputePeriod();
    }

    private void RecomputePeriod() => Volatile.Write(ref _phaseStep, 1.0 / (PeriodSeconds * _sampleRate));

    /// <inheritdoc/>
    protected override void SetEffectParam(int paramId, double value)
    {
        switch (paramId)
        {
            case EnabledParamId: SetEnabled(value != 0); break;
            case BeatsParamId: Beats = value; break;
        }
    }

    /// <inheritdoc/>
    protected override void ResetControlTargets() => SetEnabled(false);

    /// <inheritdoc/>
    protected override void ResetState()
    {
        Array.Clear(_ic1);
        Array.Clear(_ic2);
        _phase = 0;
        _wet = 0f;
        _wasOn = false;
        _coefCountdown = 0;
    }

    private void UpdateCoefficients(double phase)
    {
        double c = 0.5 * (1.0 + Math.Cos(2.0 * Math.PI * phase)); // 1 at the cycle's ends, 0 in the middle
        double hz = Math.Exp(_logMin + _logSpan * c);
        double g = Math.Tan(Math.PI * hz / _sampleRate);
        double a1 = 1.0 / (1.0 + g * (g + _k));
        _a1 = (float)a1;
        _a2 = (float)(g * a1);
        _a3 = (float)(g * g * a1);
    }

    /// <inheritdoc/>
    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        bool on = Volatile.Read(ref _enabled) != 0;
        if (on && !_wasOn && _wet == 0f)
        {
            Array.Clear(_ic1);
            Array.Clear(_ic2);
            _phase = 0;
            _coefCountdown = 0;
        }
        _wasOn = on;
        if (!on && _wet == 0f) return;

        double step = Volatile.Read(ref _phaseStep);
        float target = on ? 1f : 0f;
        float wet = _wet;
        double phase = _phase;
        int chCount = Math.Min(channels, _channels);
        int frames = buffer.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            if (_coefCountdown-- <= 0)
            {
                UpdateCoefficients(phase);
                _coefCountdown = CoefficientFrames - 1;
            }
            if (wet < target) wet = MathF.Min(target, wet + _rampStep);
            else if (wet > target) wet = MathF.Max(target, wet - _rampStep);

            float a1 = _a1, a2 = _a2, a3 = _a3;
            int b = i * channels;
            for (int ch = 0; ch < chCount; ch++)
            {
                float x = buffer[b + ch];
                float ic1 = _ic1[ch], ic2 = _ic2[ch];
                float v3 = x - ic2;
                float v1 = a1 * ic1 + a2 * v3;
                float v2 = ic2 + a2 * ic1 + a3 * v3;
                _ic1[ch] = 2f * v1 - ic1;
                _ic2[ch] = 2f * v2 - ic2;
                buffer[b + ch] = x + (v2 - x) * wet;
            }

            phase += step;
            if (phase >= 1.0) phase -= 1.0;
        }
        _wet = wet;
        _phase = phase;
    }

    /// <inheritdoc/>
    public override float ProcessSample(float sample, int channel) => sample; // not on any playback path
}
