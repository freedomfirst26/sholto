using System.Text.Json;

namespace Sholto.App.Setup.Releases;

public sealed class ReleaseAssetFactory : IReleaseAssetFactory
{
    private const string TagKey = "tag_name";
    private const string AssetsKey = "assets";
    private const string NameKey = "name";
    private const string DownloadKey = "browser_download_url";
    private const string DigestKey = "digest";
    private const string Sha256Prefix = "sha256:";

    public ReleaseAsset? Create(string json, string archiveName, out string tag)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var named = root.GetProperty(TagKey).GetString();
        if (string.IsNullOrEmpty(named)) throw new KeyNotFoundException(TagKey);
        tag = named;

        if (!root.TryGetProperty(AssetsKey, out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        foreach (var asset in assets.EnumerateArray())
        {
            if (asset.TryGetProperty(NameKey, out var name) && name.GetString() == archiveName
                && asset.TryGetProperty(DownloadKey, out var download)
                && Uri.TryCreate(download.GetString(), UriKind.Absolute, out var uri))
            {
                return new ReleaseAsset(tag, uri, Sha256Of(asset));
            }
        }

        return null;
    }

    /// <summary>GitHub hashes every uploaded asset and lists it as <c>"digest": "sha256:&lt;hex&gt;"</c>; null when absent.</summary>
    private string? Sha256Of(JsonElement asset) =>
        asset.TryGetProperty(DigestKey, out var digest) && digest.ValueKind == JsonValueKind.String
        && digest.GetString() is { } value && value.StartsWith(Sha256Prefix, StringComparison.OrdinalIgnoreCase)
            ? value[Sha256Prefix.Length..].ToLowerInvariant()
            : null;
}
