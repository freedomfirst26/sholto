using System.Text.Json;

namespace Sholto.App.Analysis.Stems;

/// <inheritdoc cref="IStemManifestFile"/>
public sealed class StemManifestFile : IStemManifestFile
{
    /// <summary>The one layout this build reads: 16-bit stereo WAVs and a divisor per stem.</summary>
    public const int FormatVersion = 1;

    private const int WavHeaderBytes = 44;
    private const int BytesPerFrame = 4;

    private readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    public StemSetManifest? Read(StemPaths stems)
    {
        StemSetManifest? manifest;
        try
        {
            if (!File.Exists(stems.Manifest)) return null;
            manifest = JsonSerializer.Deserialize<StemSetManifest>(File.ReadAllText(stems.Manifest), _json);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }

        if (manifest is not { FormatVersion: FormatVersion, Divisors: { } divisors }) return null;
        long bytes = WavHeaderBytes + (long)manifest.SampleCount * BytesPerFrame;
        foreach (var path in stems.All)
        {
            if (!divisors.TryGetValue(Path.GetFileNameWithoutExtension(path), out var divisor) || !(divisor > 0) || !float.IsFinite(divisor)) return null;
            var file = new FileInfo(path);
            if (!file.Exists || file.Length != bytes) return null;
        }
        return manifest;
    }

    public void Write(StemPaths stems, StemSetManifest manifest) =>
        File.WriteAllText(stems.Manifest, JsonSerializer.Serialize(manifest, _json));
}
