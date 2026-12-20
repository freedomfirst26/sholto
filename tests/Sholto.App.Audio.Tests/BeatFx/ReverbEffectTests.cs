using Sholto.App.Audio.BeatFx;
using Sholto.TestSupport.Allocation;
using Xunit.Abstractions;

namespace Sholto.App.Audio.Tests.BeatFx;

public sealed class ReverbEffectTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;
    private readonly BeatFxSignals _s = new();

    private ReverbEffect NewReverb(BeatFxRackOptions? options = null) =>
        new(null!, _s.Format, new TempoMath(), new EffectOutputStage(_s.Format), options ?? new BeatFxRackOptions());

    [Fact]
    public void An_impulse_decays_60_db_in_the_beat_synced_rt60()
    {
        var reverb = NewReverb();
        reverb.SetTempo(120);
        reverb.SetParam(ReverbEffect.BeatsParamId, 4);
        reverb.SetParam(ReverbEffect.EnabledParamId, 1);
        double rt60 = 4 * 60.0 / 120;
        Assert.Equal(rt60, reverb.DecaySeconds, 9);

        var input = _s.Silence(0.1 + 3.0);
        int impulse = _s.Frames(0.1);
        input[2 * impulse] = input[2 * impulse + 1] = 1f;
        var left = _s.Left(_s.Run([reverb], input));

        int window = _s.Frames(0.05);
        double peak = 0;
        int peakAt = 0;
        for (int t = impulse + 1; t + window < left.Length; t += window / 5)
        {
            double r = _s.Rms(left, t, window);
            if (r > peak) { peak = r; peakAt = t; }
        }
        int fell = -1;
        for (int t = peakAt; t + window < left.Length; t += window / 5)
            if (20 * Math.Log10(_s.Rms(left, t, window) / peak) <= -60) { fell = t; break; }
        Assert.True(fell > 0, "the tail never fell 60 dB");
        double seconds = (fell - impulse) / (double)BeatFxSignals.Rate;
        _output.WriteLine($"60 dB after {seconds:F3} s (RT60 {rt60} s)");
        Assert.InRange(seconds, rt60 * 0.75, rt60 * 1.25);
    }

    [Fact]
    public void Off_lets_the_tail_ring_and_new_input_passes_dry()
    {
        var a = NewReverb();
        var b = NewReverb();
        foreach (var r in new[] { a, b })
        {
            r.SetParam(ReverbEffect.EnabledParamId, 1);
            var burst = _s.Noise(0.2, seed: 11);
            _s.Run([r], burst);
            r.SetParam(ReverbEffect.EnabledParamId, 0);
            _s.Run([r], _s.Silence(0.1)); // let the 5 ms input ramp close before the new input arrives
        }

        var tone = _s.Sine(1.5, 440);
        var withTone = _s.Run([a], tone);
        var withSilence = _s.Run([b], _s.Silence(1.5));

        var tailOverTone = new float[tone.Length];
        for (int i = 0; i < tone.Length; i++) tailOverTone[i] = withTone[i] - tone[i];
        int from = 0;
        float leak = _s.MaxDiff(tailOverTone[from..], withSilence[from..]);
        _output.WriteLine($"leak {leak}");
        Assert.True(leak < 1e-5f, $"new input should not enter the reverb ({leak})");

        var tail = _s.Left(withSilence);
        double early = _s.Rms(tail, 0, _s.Frames(0.1));
        double late = _s.Rms(tail, _s.Frames(1.3), _s.Frames(0.1));
        Assert.True(early > 1e-4, $"tail should ring after off (rms {early})");
        Assert.True(late < early * 0.5, $"tail should decay ({early} -> {late})");
    }

    [Fact]
    public void Beats_are_clamped_and_the_decay_time_to_the_options()
    {
        var reverb = NewReverb();
        reverb.SetTempo(120);
        reverb.SetParam(ReverbEffect.BeatsParamId, 100);
        Assert.Equal(16, reverb.Beats);
        Assert.Equal(8.0, reverb.DecaySeconds, 9);
        reverb.SetTempo(60);
        Assert.Equal(12.0, reverb.DecaySeconds, 9); // 16 s clamped to ReverbMaxSeconds
        reverb.SetParam(ReverbEffect.BeatsParamId, 1);
        reverb.SetTempo(400);
        Assert.Equal(0.3, reverb.DecaySeconds, 9);  // 0.15 s clamped to ReverbMinSeconds
    }

    [Fact]
    public void ProcessBuffer_allocates_nothing()
    {
        var reverb = NewReverb();
        reverb.SetParam(ReverbEffect.EnabledParamId, 1);
        var buffer = _s.Sine(513.0 / BeatFxSignals.Rate, 440);
        reverb.Process(buffer, 2); // warm up (JIT)

        var result = new AllocationWindows(5).Measure(() =>
        {
            for (int i = 0; i < 3; i++) reverb.Process(buffer, 2);
        });
        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }
}
