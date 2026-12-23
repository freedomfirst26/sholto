namespace Sholto.App.Analysis.Stems;

/// <summary>What the stem worker writes beside the four stem files (<see cref="StemPaths.Manifest"/>). The files are 16-bit, so a stem
/// louder than full scale was divided to fit; without its divisor it plays too quiet and the missing part turns up in Other. A set
/// without a manifest was made before the divisors were kept.</summary>
/// <param name="FormatVersion">The layout of the set.</param>
/// <param name="Model">The separation model.</param>
/// <param name="Decoder">How the source was decoded, which decides where its first sample is.</param>
/// <param name="SampleRate">The rate of the stem files.</param>
/// <param name="SampleCount">Samples per channel in each stem file.</param>
/// <param name="Divisors">Per stem name (drums, vocals, bass, other), what its samples were divided by.</param>
public sealed record StemSetManifest(
    int FormatVersion, string Model, string Decoder, int SampleRate, int SampleCount, IReadOnlyDictionary<string, float> Divisors)
{
    /// <summary>What to multiply the stem in <paramref name="stemPath"/> by: its file is named for the stem.</summary>
    public float DivisorOf(string stemPath) => Divisors[Path.GetFileNameWithoutExtension(stemPath)];
}
