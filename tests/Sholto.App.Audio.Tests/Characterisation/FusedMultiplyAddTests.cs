using Microsoft.Extensions.Options;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary><see cref="PolyphaseSincReader"/> rounds every multiply and every add on its own, so a port must not use a
/// fused multiply-add.</summary>
public sealed class FusedMultiplyAddTests
{
    private const int Frames = 512;
    private const double Start = 1000.25;
    private const int SourceFrames = 20_000;

    [Theory]
    [InlineData(0.97f)]
    [InlineData(1.0001f)]
    [InlineData(-0.5f)]
    [InlineData(2.5f)]
    [InlineData(-1.5f)]
    public void Reader_MatchesTheUnfusedTwin_AndNotTheFusedOne(float speed)
    {
        var options = Options.Create(new VarispeedOptions());
        var kernel = new SincKernel(options);
        var source = Noise();
        var output = new float[Frames * 2];
        double position = Start;

        int written = new PolyphaseSincReader(kernel, options).Read(new ArrayGrainSource(source), output, Frames,
            speed, speed, 0, Frames, ref position, SourceFrames - 2, SourceFrames - 2);

        Assert.Equal(Frames, written);
        Assert.Equal(Bits(new ScalarSincRead(kernel, source, fused: false).Read(Start, speed, Frames)), Bits(output));
        Assert.NotEqual(Bits(new ScalarSincRead(kernel, source, fused: true).Read(Start, speed, Frames)), Bits(output));
    }

    private float[] Noise()
    {
        var random = new Random(7);
        var samples = new float[SourceFrames * 2];
        for (int i = 0; i < samples.Length; i++) samples[i] = (float)(random.NextDouble() * 2 - 1);
        return samples;
    }

    private int[] Bits(float[] values) => Array.ConvertAll(values, BitConverter.SingleToInt32Bits);
}
