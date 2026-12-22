using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio;

public interface IStemMixtureBalancer
{
    StemSamples Balance(StemSamples stems, float[]? mixture);

    StemSamples Balance(StemSamples stems, ReadOnlySpan<float> mixture);
}
