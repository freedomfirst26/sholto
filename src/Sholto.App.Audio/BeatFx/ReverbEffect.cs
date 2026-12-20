using System.Threading;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.BeatFx;

/// <summary>
/// The Beat FX Reverb: a Freeverb-style room. Per channel, eight parallel damped comb filters feed four series allpasses.
/// The decay time (RT60, the time the tail takes to fall 60 dB) is <see cref="Beats"/> beats at the deck's tempo, clamped
/// to <see cref="BeatFxRackOptions.ReverbMinSeconds"/>..<see cref="BeatFxRackOptions.ReverbMaxSeconds"/>; each comb's
/// feedback is <c>10^(-3·len/(RT60·fs))</c>, so every comb falls 60 dB in the same time.
///
/// Switching it off gates only the <b>input</b> into the combs (over ~5 ms), so the tail rings out like a real reverb send;
/// the dry sound always passes. Output = dry + wet × <see cref="BeatFxRackOptions.ReverbWetGain"/>.
///
/// Lock-free like <see cref="EchoEffect"/>: control threads compute the comb coefficients and publish them with
/// <see cref="Volatile"/>; the audio thread reads them. All delay lines are allocated in the constructor.
/// </summary>
public sealed class ReverbEffect : DeckEffect, ITempoSyncedEffect
{
    /// <inheritdoc/>
    public override string EffectId => "reverb";

    /// <summary>Id of the on/off parameter.</summary>
    public const int EnabledParamId = 0;

    /// <summary>Id of the decay-length parameter, in beats.</summary>
    public const int BeatsParamId = 1;

    private const double MinBeats = 1, MaxBeats = 16, DefaultBeats = 4;

    // Freeverb's topology, in samples at its reference rate (Jezar's public-domain tuning); scaled to the real rate.
    private const double ReferenceRate = 44100.0;
    private readonly int[] _combTuning = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
    private readonly int[] _allpassTuning = [556, 441, 341, 225];
    private const int StereoSpread = 23;
    private const float AllpassGain = 0.5f;

    // Adding then subtracting this flushes denormals out of the comb filter memory once a tail has decayed.
    private const float DenormalGuard = 1e-18f;

    private readonly EffectParam[] _paramTable;
    private readonly int _sampleRate;
    private readonly int _channels;
    private readonly int _combs;
    private readonly int _allpasses;
    private readonly float[][] _combLine;     // [ch * _combs + k]
    private readonly int[] _combPos;
    private readonly float[] _combStore;
    private readonly float[] _combFeedback;   // any thread writes, Volatile-accessed per element
    private readonly float[][] _allpassLine;  // [ch * _allpasses + a]
    private readonly int[] _allpassPos;
    private readonly float _damp;
    private readonly float _wetGain;
    private readonly float _inputScale;
    private readonly float _gainAlpha;
    private readonly double _minSeconds;
    private readonly double _maxSeconds;

    private int _enabled; // 0/1, Volatile-accessed
    private double _beats = DefaultBeats;
    private double _bpm = DeckMixer.DefaultBpm;

    // Audio-thread-only.
    private float _inputGain;

    internal ReverbEffect(SfEngine engine, AudioFormat format, ITempoMath tempoMath, IEffectOutputStage outputStage, BeatFxRackOptions options)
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
        _combs = _combTuning.Length;
        _allpasses = _allpassTuning.Length;
        double scale = _sampleRate / ReferenceRate;

        _combLine = new float[_channels * _combs][];
        _combPos = new int[_combLine.Length];
        _combStore = new float[_combLine.Length];
        _combFeedback = new float[_combLine.Length];
        _allpassLine = new float[_channels * _allpasses][];
        _allpassPos = new int[_allpassLine.Length];
        for (int ch = 0; ch < _channels; ch++)
        {
            int spread = (ch & 1) * StereoSpread;
            for (int k = 0; k < _combs; k++)
                _combLine[ch * _combs + k] = new float[Math.Max(1, (int)Math.Round((_combTuning[k] + spread) * scale))];
            for (int a = 0; a < _allpasses; a++)
                _allpassLine[ch * _allpasses + a] = new float[Math.Max(1, (int)Math.Round((_allpassTuning[a] + spread) * scale))];
        }

        _damp = (float)Math.Clamp(options.ReverbDamping, 0.0, 1.0);
        _wetGain = (float)options.ReverbWetGain;
        _inputScale = (float)options.ReverbInputGain / _channels;
        _minSeconds = options.ReverbMinSeconds;
        _maxSeconds = options.ReverbMaxSeconds;
        _gainAlpha = tempoMath.FiveMsGainAlpha(_sampleRate);
        RecomputeFeedback();
    }

    /// <inheritdoc/>
    public override ReadOnlySpan<EffectParam> Params => _paramTable;

    /// <summary>Decay length in beats, clamped to 1..16. Any thread.</summary>
    public double Beats
    {
        get => _beats;
        set { _beats = Math.Clamp(value, MinBeats, MaxBeats); RecomputeFeedback(); }
    }

    /// <summary>The decay time the combs are tuned to now, in seconds (RT60).</summary>
    public double DecaySeconds => Math.Clamp(_beats * 60.0 / _bpm, _minSeconds, _maxSeconds);

    /// <summary>Feed the reverb (on) or let its tail ring out (off). Any thread.</summary>
    public void SetEnabled(bool on) => Volatile.Write(ref _enabled, on ? 1 : 0);

    /// <inheritdoc/>
    public void SetTempo(double bpm)
    {
        _bpm = bpm > 0 ? bpm : DeckMixer.DefaultBpm;
        RecomputeFeedback();
    }

    private void RecomputeFeedback()
    {
        double rt60 = DecaySeconds;
        for (int i = 0; i < _combLine.Length; i++)
        {
            double g = Math.Pow(10.0, -3.0 * _combLine[i].Length / (rt60 * _sampleRate));
            Volatile.Write(ref _combFeedback[i], (float)g);
        }
    }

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
        _inputGain = 0f;
        foreach (var line in _combLine) Array.Clear(line);
        foreach (var line in _allpassLine) Array.Clear(line);
        Array.Clear(_combPos);
        Array.Clear(_combStore);
        Array.Clear(_allpassPos);
    }

    /// <inheritdoc/>
    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        float target = Volatile.Read(ref _enabled) != 0 ? 1f : 0f;
        float gain = _inputGain;
        float damp = _damp, undamp = 1f - _damp;
        int chCount = Math.Min(channels, _channels);
        int frames = buffer.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            gain += (target - gain) * _gainAlpha;
            int b = i * channels;
            float sum = 0f;
            for (int ch = 0; ch < chCount; ch++) sum += buffer[b + ch];
            float input = sum * _inputScale * gain;

            for (int ch = 0; ch < chCount; ch++)
            {
                float acc = 0f;
                int c0 = ch * _combs;
                for (int k = 0; k < _combs; k++)
                {
                    int idx = c0 + k;
                    var line = _combLine[idx];
                    int pos = _combPos[idx];
                    float o = line[pos];
                    float store = o * undamp + _combStore[idx] * damp;
                    store = store + DenormalGuard - DenormalGuard;
                    _combStore[idx] = store;
                    line[pos] = input + store * Volatile.Read(ref _combFeedback[idx]);
                    if (++pos == line.Length) pos = 0;
                    _combPos[idx] = pos;
                    acc += o;
                }

                int a0 = ch * _allpasses;
                for (int a = 0; a < _allpasses; a++)
                {
                    int idx = a0 + a;
                    var line = _allpassLine[idx];
                    int pos = _allpassPos[idx];
                    float bo = line[pos];
                    line[pos] = acc + bo * AllpassGain;
                    acc = bo - acc;
                    if (++pos == line.Length) pos = 0;
                    _allpassPos[idx] = pos;
                }

                buffer[b + ch] += acc * _wetGain;
            }
        }
        _inputGain = gain;
    }

    /// <inheritdoc/>
    public override float ProcessSample(float sample, int channel) => sample; // not on any playback path
}
