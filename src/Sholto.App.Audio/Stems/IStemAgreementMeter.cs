using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio.Stems;

public interface IStemAgreementMeter
{
    /// <summary>Compares <paramref name="mixture"/> (48 kHz stereo) with the sum of <paramref name="stems"/> on a few stretches. Null when
    /// they share too little sound to tell. A few ms for stems that agree, up to a few hundred for a set that does not: never on the app or audio thread.</summary>
    StemAgreement? Measure(StemSamples stems, ReadOnlySpan<float> mixture);
}
