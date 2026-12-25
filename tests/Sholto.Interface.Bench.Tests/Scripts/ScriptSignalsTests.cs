using Sholto.Interface.Bench.Scripts;

namespace Sholto.Interface.Bench.Tests.Scripts;

/// <summary>The script format's generators, whose bits the Rust command line tool has to match.</summary>
public sealed class ScriptSignalsTests
{
    private readonly ScriptSignals _signals = new();

    /// <summary>The check value of docs/plans/rust-engine/frozen/script-format.md.</summary>
    [Fact]
    public void Tones_MakesTheCheckValue()
    {
        float[] tones = _signals.Tones(1, 3, [new(110, 0.22f), new(1200, 0.18f), new(7500, 0.10f)], 0.01f);

        Assert.Equal(
            [0xBF00EFFAu, 0xBE79E891u, 0xBED6A634u, 0xBE215E81u, 0xBEAB7F0Cu, 0xBDA3EADFu],
            tones.Select(BitConverter.SingleToUInt32Bits));
    }

    [Fact]
    public void Noise_IsTheSeededXorshift()
    {
        float[] noise = _signals.Noise(0, 2, 1f);

        // Seed 0 gives state 1; the first value after one xorshift of 1 is state 270369.
        Assert.Equal((270369 / 256 - 8388608) / 8388608f, noise[0]);
        Assert.NotEqual(noise[0], noise[1]);
        Assert.All(noise, v => Assert.InRange(v, -1f, 1f));
    }

    [Fact]
    public void Clicks_AreSquareBurstsThatFade_OnBothSides()
    {
        float[] clicks = _signals.Clicks(120, 24_001, 0.5f);

        Assert.Equal(0.5f, clicks[0]);
        Assert.Equal(clicks[0], clicks[1]);
        Assert.Equal(-(0.5f * (72f / 96f)), clicks[24 * 2]);
        Assert.Equal(0f, clicks[96 * 2]);
        Assert.Equal(0.5f, clicks[24_000 * 2]);
    }

    [Fact]
    public void Silence_IsZeros()
    {
        Assert.Equal(new float[8], _signals.Silence(4));
    }
}
