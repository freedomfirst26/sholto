using System.Numerics;
using System.Runtime.Intrinsics;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary>The order in which .NET adds vector lanes. Float addition is not associative, so a port of the sinc read
/// has to add in the same order. See docs/plans/rust-engine/findings/dotnet-arithmetic.md.</summary>
public sealed class LaneOrderTests
{
    private const int Trials = 100_000;

    [Fact]
    public void Vector256Sum_AddsAdjacentPairs()
    {
        var random = new Random(12345);
        var lanes = new float[8];
        int sequentialDiffers = 0;
        for (int t = 0; t < Trials; t++)
        {
            Fill(random, lanes);
            float sum = Vector256.Sum(Vector256.Create(lanes.AsSpan()));
            Assert.Equal(Bits(Pairs(lanes)), Bits(sum));
            if (Bits(Sequential(lanes)) != Bits(sum)) sequentialDiffers++;
        }
        Assert.True(sequentialDiffers > 0, "the inputs do not tell the two orders apart");
    }

    /// <summary>With hardware vectors Dot adds adjacent pairs over 4 or 8 lanes; without, it adds in sequence.</summary>
    [Fact]
    public void VectorDot_AddsPairsWithHardwareAndSequentiallyWithout()
    {
        Assert.Contains(Vector<float>.Count, new[] { 4, 8 });
        var random = new Random(54321);
        var lanes = new float[Vector<float>.Count];
        for (int t = 0; t < Trials; t++)
        {
            Fill(random, lanes);
            float expected = Vector.IsHardwareAccelerated ? Pairs(lanes) : Sequential(lanes);
            Assert.Equal(Bits(expected), Bits(Vector.Dot(new Vector<float>(lanes), Vector<float>.One)));
        }
    }

    private void Fill(Random random, float[] lanes)
    {
        for (int i = 0; i < lanes.Length; i++)
            lanes[i] = (float)((random.NextDouble() * 2 - 1) * Math.Pow(2, random.Next(-12, 13)));
    }

    /// <summary>((x0+x1)+(x2+x3))+((x4+x5)+(x6+x7)), for any power-of-two length.</summary>
    private float Pairs(ReadOnlySpan<float> x) =>
        x.Length == 1 ? x[0] : Pairs(x[..(x.Length / 2)]) + Pairs(x[(x.Length / 2)..]);

    private float Sequential(ReadOnlySpan<float> x)
    {
        float sum = 0f;
        foreach (float v in x) sum += v;
        return sum;
    }

    private int Bits(float value) => BitConverter.SingleToInt32Bits(value);
}
