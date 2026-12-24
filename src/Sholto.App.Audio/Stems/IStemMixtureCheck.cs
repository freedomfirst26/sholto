using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio.Stems;

public interface IStemMixtureCheck
{
    /// <summary>Compares the stems' sum with the track they were made from, on a few stretches. Changes neither.</summary>
    StemMixtureAgreement Check(StemSamples stems, ReadOnlySpan<float> mixture);
}
