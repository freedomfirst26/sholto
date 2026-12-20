using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio.Tests.Pooling;

public class PooledBalanceTests
{
    [Fact]
    public void Balancing_pooled_stems_touches_only_their_length()
    {
        SampleBuffer Stem(float value)
        {
            var array = new float[8];
            Array.Fill(array, value);
            return new SampleBuffer(array, 6, pool: null);
        }

        var stems = new StemSamples(Stem(0.1f), Stem(0.2f), Stem(0.3f), Stem(9f));
        var mixture = new float[] { 1, 1, 1, 1, 1, 1, 7, 7 };

        new StemMixtureBalancer().Balance(stems, mixture.AsSpan(0, 6));

        for (int i = 0; i < 6; i++) Assert.Equal(1f - (0.1f + 0.2f + 0.3f), stems.Other[i], 1e-6f);
        Assert.Equal(9f, stems.Other[6]);
        Assert.Equal(9f, stems.Other[7]);
    }
}
