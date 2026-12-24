namespace Sholto.StemWorker.Output;

/// <summary>What is written beside the four stem files (<c>stems.json</c>): what a reader needs to get back exactly what the model
/// produced. The app reads it with its own type of the same shape (<c>Sholto.App.Analysis.Stems.StemSetManifest</c>); the worker
/// references no app project, and a round-trip test keeps the two together.</summary>
/// <param name="FormatVersion">The layout of the set; a reader that does not know it separates the track again.</param>
/// <param name="Model">The separation model.</param>
/// <param name="Decoder">How the source was decoded, which decides where its first sample is.</param>
/// <param name="SampleRate">The rate of the stem files.</param>
/// <param name="SampleCount">Samples per channel in each stem file.</param>
/// <param name="Divisors">Per stem name, what its samples were divided by to fit 16 bits; multiply by it when reading.</param>
public sealed record StemSetManifest(
    int FormatVersion, string Model, string Decoder, int SampleRate, int SampleCount, IReadOnlyDictionary<string, float> Divisors);
