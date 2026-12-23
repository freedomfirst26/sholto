using Sholto.App.Audio.Mixing;
using Sholto.TestSupport.Allocation;
using Xunit;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>The bus limiter on its own: transparent (only delayed) under the ceiling, never over it, and allocation-free.</summary>
public class PeakLimiterTests
{
    private const int Rate = 48000;

    private PeakLimiter Limiter() => new(Rate, ceilingDb: -1.0, lookaheadMs: 1.5, releaseMs: 80);

    private float[] Tone(int frames, int channels, Func<int, float> amplitude)
    {
        var buffer = new float[frames * channels];
        for (int f = 0; f < frames; f++)
        {
            float s = amplitude(f) * MathF.Sin(2 * MathF.PI * 997 * f / Rate);
            for (int c = 0; c < channels; c++) buffer[f * channels + c] = s;
        }
        return buffer;
    }

    [Fact]
    public void Under_the_ceiling_the_bus_is_only_delayed_bit_for_bit()
    {
        var limiter = Limiter();
        var input = Tone(4800, 2, _ => 0.8f);
        var output = (float[])input.Clone();
        limiter.Process(output, 2, 0);

        int delay = limiter.LatencyFrames;
        Assert.Equal(72, delay);
        for (int i = 0; i < delay * 2; i++) Assert.Equal(0f, output[i]);
        for (int i = delay * 2; i < output.Length; i++) Assert.Equal(input[i - delay * 2], output[i]);
    }

    [Fact]
    public void A_sudden_peak_never_crosses_the_ceiling()
    {
        var limiter = Limiter();
        // Quiet, then a jump to +18 dBFS, then quiet again: the worst case for an attack.
        var buffer = Tone(48000, 2, f => f is >= 10000 and < 20000 ? 8f : 0.3f);
        for (int start = 0; start < 48000; start += 960)
            limiter.Process(buffer.AsSpan(start * 2, 960 * 2), 2, 0);
        Assert.All(buffer, s => Assert.True(MathF.Abs(s) <= limiter.Ceiling, $"{s}"));
    }

    [Fact]
    public void Only_its_own_two_channels_of_a_four_channel_buffer_are_touched()
    {
        var limiter = Limiter();
        var buffer = Tone(4800, 4, _ => 4f);
        var before = (float[])buffer.Clone();
        limiter.Process(buffer, 4, 2);
        for (int f = 0; f < 4800; f++)
        {
            Assert.Equal(before[f * 4], buffer[f * 4]);
            Assert.Equal(before[f * 4 + 1], buffer[f * 4 + 1]);
            Assert.True(MathF.Abs(buffer[f * 4 + 2]) <= limiter.Ceiling);
        }
    }

    [Fact]
    public void After_the_peak_the_gain_recovers_to_unity()
    {
        var limiter = Limiter();
        var hot = Tone(4800, 2, _ => 4f);
        limiter.Process(hot, 2, 0);
        var quiet = Tone(48000, 2, _ => 0.5f);
        limiter.Process(quiet, 2, 0);
        float peak = 0;
        for (int i = quiet.Length - 4800 * 2; i < quiet.Length; i++) peak = MathF.Max(peak, MathF.Abs(quiet[i]));
        Assert.Equal(0.5f, peak, 3);
    }

    [Fact]
    public void Processing_allocates_nothing()
    {
        var limiter = Limiter();
        var buffer = Tone(960, 4, f => f % 300 < 150 ? 6f : 0.2f);
        limiter.Process(buffer, 4, 0);
        var result = new AllocationWindows(50).Measure(() => limiter.Process(buffer, 4, 0));
        Assert.Equal(0, result.AllocatingWindows);
    }
}
