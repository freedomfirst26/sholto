using System.Text.Json;
using Sholto.App.Analysis.Stems;

namespace Sholto.TestSupport.Decks;

/// <summary>Writes the manifest of a stem set a test laid down itself, so the set counts as one of today's worker's.</summary>
internal sealed class StemSetManifestFile
{
    public void Write(StemPaths paths, long samples = 0, StemDivisors? divisors = null, int version = StemSetManifest.CurrentVersion) =>
        File.WriteAllText(paths.Manifest, JsonSerializer.Serialize(
            new StemSetManifest(version, StemPaths.ModelDir, 44100, samples, "test", divisors ?? new StemDivisors(1, 1, 1, 1))));
}
