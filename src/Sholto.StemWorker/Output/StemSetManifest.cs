namespace Sholto.StemWorker.Output;

/// <summary>What is written beside the four stem files as <c>stems.json</c>, so a reader gets back the level the model produced: each
/// sample in a file times that stem's divisor. The app reads it with its own copy of this contract
/// (<c>Sholto.App.Analysis.Stems.StemSetManifest</c>): the worker shares no code with the app.</summary>
/// <param name="Version">See <see cref="CurrentVersion"/>.</param>
/// <param name="Model">The separation model (<c>htdemucs</c>).</param>
/// <param name="SampleRate">The files' sample rate.</param>
/// <param name="Samples">Samples per channel in every file.</param>
/// <param name="Decoder">How the track was decoded before separating it.</param>
/// <param name="Divisors">Stem name to what it was divided by to fit 16 bits; 1 when it fitted.</param>
public sealed record StemSetManifest(
    int Version, string Model, int SampleRate, int Samples, string Decoder, IReadOnlyDictionary<string, float> Divisors)
{
    /// <summary>Raise it when older sets must be separated again (the app trusts only the version it knows).</summary>
    public const int CurrentVersion = 1;
}
