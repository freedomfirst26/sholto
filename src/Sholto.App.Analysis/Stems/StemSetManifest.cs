namespace Sholto.App.Analysis.Stems;

/// <summary>What the stem worker writes beside a set of stem files (<c>stems.json</c>). The files are 16-bit, so a stem whose peak
/// passes full scale is divided down to fit; <see cref="Divisors"/> says by how much, and reading a stem multiplies by it again.
/// A set without a manifest predates it: neither its level nor its timing against the track is known.</summary>
/// <param name="Version">The format version; only <see cref="CurrentVersion"/> is read. The worker's own copy of this contract is
/// <c>Sholto.StemWorker.Output.StemSetManifest</c>, and the round-trip tests hold the two together.</param>
/// <param name="Model">The separation model.</param>
/// <param name="SampleRate">The stem files' sample rate.</param>
/// <param name="Samples">Samples per channel in every stem file.</param>
/// <param name="Decoder">How the track was decoded for the separation, for diagnosis.</param>
/// <param name="Divisors">What each stem was divided by before it was written.</param>
public sealed record StemSetManifest(int Version, string Model, int SampleRate, long Samples, string Decoder, StemDivisors? Divisors)
{
    /// <summary>The version this app reads. Raise it with the worker's when a set can no longer be read, or trusted, as before:
    /// every older set is then separated again when its track is next loaded.</summary>
    public const int CurrentVersion = 1;
}
