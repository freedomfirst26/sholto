using System.Text.Json;

namespace Sholto.App.Analysis.Stems;

/// <inheritdoc cref="IStemSetManifestReader"/>
public sealed class StemSetManifestReader : IStemSetManifestReader
{
    // Format fact: the stem files are 16-bit stereo.
    private const int BytesPerFrame = 4;

    private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    /// <inheritdoc/>
    public StemSetManifest? TryRead(StemPaths paths)
    {
        try
        {
            if (!File.Exists(paths.Manifest)) return null;
            var manifest = JsonSerializer.Deserialize<StemSetManifest>(File.ReadAllText(paths.Manifest), _json);
            return manifest is { Version: StemSetManifest.CurrentVersion, Divisors.AreValid: true }
                && paths.All.All(p => File.Exists(p) && new FileInfo(p).Length >= manifest.Samples * BytesPerFrame)
                    ? manifest
                    : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
