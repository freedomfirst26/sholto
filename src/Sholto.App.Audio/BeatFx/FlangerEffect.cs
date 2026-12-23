using System.Threading;
using SoundFlow.Structs;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.Data.Effects;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.BeatFx;

/// <summary>
/// The Beat FX Flanger: a short feedback delay whose length a triangle LFO sweeps between
/// <see cref="BeatFxRackOptions.FlangerMinDelayMs"/> and <see cref="BeatFxRackOptions.FlangerMaxDelayMs"/>. One LFO cycle
/// lasts <see cref="Beats"/> beats at the deck's tempo, and starts again from the shortest delay each time the flanger is
/// switched on. Output = ½·dry + ½·delayed, so the comb notches go deep.
///
/// Switching on or off ramps between the dry sound and the flanged sound linearly over 5 ms; once fully off, the output
/// is exactly the input and the delay line is left alone.
///
/// Lock-free like <see cref="EchoEffect"/>: control threads publish the LFO step with <see cref="Volatile"/>; the audio
/// thread reads it once per buffer. The delay line is allocated in the constructor.
/// </summary>
public sealed class FlangerEffect : DeckEffect, ITempoSyncedEffect
{
    /// <inheritdoc/>
    public override string EffectId => DeckEffectIds.Flanger;

    /// <summary>Id of the on/off parameter.</summary>
    public const int EnabledParamId = 0;

    /// <summary>Id of the LFO-period parameter, in beats.</summary>
    public const int BeatsParamId = 1;

    private const double MinBeats = 1, MaxBeats = 32, DefaultBeats = 16;

    // Declick guard, not a DJ-tunable value (matches EffectOutputStage's 5 ms ramp).
    private const double RampSeconds = 0.005;

    // Room past the longest delay for the interpolated read.
    private const int GuardFrames = 4;

    private readonly EffectParam[] _paramTable;
    private readonly int _sampleRate;
    private readonly int _channels;
    private readonly float[][] _line;
    private readonly int _capacity;
    private readonly float _minDelay;   // frames
    private readonly float _delaySpan;  // frames
    private readonly float _feedback;
    private readonly float _rampStep;

    private int _enabled; // 0/1, Volatile-accessed
    private double _beats = DefaultBeats;
    private double _bpm = DeckMixer.DefaultBpm;
    private double _phaseStep; // LFO cycles per frame, Volatile-accessed

    // Audio-thread-only.
    private int _writePos;
    private double _phase;
    private float _wet;
    private bool _wasOn;

    internal FlangerEffect(SfEngine engine, AudioFormat format, IEffectOutputStage outputStage, BeatFxRackOptions options)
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
        _minDelay = (float)(options.FlangerMinDelayMs * 0.001 * _sampleRate);
        float maxDelay = (float)(Math.Max(options.FlangerMaxDelayMs, options.FlangerMinDelayMs) * 0.001 * _sampleRate);
        _delaySpan = maxDelay - _minDelay;
        _capacity = (int)Math.Ceiling(maxDelay) + GuardFrames;
        _line = new float[_channels][];
        for (int ch = 0; ch < _channels; ch++) _line[ch] = new float[_capacity];
        _feedback = (float)Math.Clamp(options.FlangerFeedback, 0.0, 0.95);
        _rampStep = 1f / Math.Max(1, (int)Math.Round(RampSeconds * _sampleRate));
        RecomputePeriod();
    }

    /// <inheritdoc/>
    public override ReadOnlySpan<EffectParam> Params => _paramTable;

    /// <summary>LFO period in beats, clamped to 1..32. Any thread.</summary>
    public double Beats
    {
        get => _beats;
        set { _beats = Math.Clamp(value, MinBeats, MaxBeats); RecomputePeriod(); }
    }

    /// <summary>The LFO period now, in seconds.</summary>
    public double PeriodSeconds => _beats * 60.0 / _bpm;

    /// <summary>Flange (on) or pass the sound through (off). Any thread.</summary>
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
        foreach (var line in _line) Array.Clear(line);
        _writePos = 0;
        _phase = 0;
        _wet = 0f;
        _wasOn = false;
    }

    /// <inheritdoc/>
    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        bool on = Volatile.Read(ref _enabled) != 0;
        if (on && !_wasOn && _wet == 0f)
        {
            foreach (var line in _line) Array.Clear(line);
            _phase = 0;
        }
        _wasOn = on;
        if (!on && _wet == 0f) return;

        double step = Volatile.Read(ref _phaseStep);
        float target = on ? 1f : 0f;
        float wet = _wet;
        double phase = _phase;
        int writePos = _writePos;
        int capacity = _capacity;
        int chCount = Math.Min(channels, _channels);
        int frames = buffer.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            if (wet < target) wet = MathF.Min(target, wet + _rampStep);
            else if (wet > target) wet = MathF.Max(target, wet - _rampStep);

            float tri = phase < 0.5 ? (float)(2.0 * phase) : (float)(2.0 - 2.0 * phase);
            float delay = _minDelay + _delaySpan * tri;
            float readPos = writePos - delay;
            if (readPos < 0)
            {
                readPos += capacity;
                if (readPos >= capacity) readPos = 0f; // a hair below 0 rounds up to capacity in float
            }
            int i0 = (int)readPos;
            float frac = readPos - i0;
            int i1 = i0 + 1 == capacity ? 0 : i0 + 1;

            int b = i * channels;
            for (int ch = 0; ch < chCount; ch++)
            {
                var line = _line[ch];
                float x = buffer[b + ch];
                float delayed = line[i0] + (line[i1] - line[i0]) * frac;
                line[writePos] = x + delayed * _feedback;
                float flanged = 0.5f * x + 0.5f * delayed;
                buffer[b + ch] = x + (flanged - x) * wet;
            }

            if (++writePos == capacity) writePos = 0;
            phase += step;
            if (phase >= 1.0) phase -= 1.0;
        }
        _wet = wet;
        _phase = phase;
        _writePos = writePos;
    }

    /// <inheritdoc/>
    public override float ProcessSample(float sample, int channel) => sample; // not on any playback path
}
