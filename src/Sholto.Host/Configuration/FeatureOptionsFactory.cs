using System.Text.Json;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Host.Configuration;

public sealed class FeatureOptionsFactory : IFeatureOptionsFactory
{
    private const string SectionName = "Features";

    public FeatureOptions Create(string settingsJson)
    {
        using var doc = JsonDocument.Parse(settingsJson,
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var section in doc.RootElement.EnumerateObject())
        {
            if (!section.Name.Equals(SectionName, StringComparison.OrdinalIgnoreCase)) continue;
            var read = section.Value.Deserialize<FeatureOptions>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (read is not null) return read;
        }
        return new FeatureOptions();
    }
}
