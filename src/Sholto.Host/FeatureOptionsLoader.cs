using System.Text.Json;
using Sholto.Data;
using Sholto.Interface.MainUI;

namespace Sholto.Host;

/// <summary>Reads the <see cref="FeatureOptions"/> from the <c>Features</c> section of the user's
/// <c>settings.json</c>, so a flag flips without a rebuild. A missing or malformed file leaves every flag
/// at its default.</summary>
public sealed class FeatureOptionsLoader(ILogFactory logs, string path)
{
    private readonly ILog _log = logs.Create("Features");
    private readonly string _path = path;

    public FeatureOptions Load()
    {
        var options = new FeatureOptions();
        try
        {
            if (!File.Exists(_path)) return options;
            using var doc = JsonDocument.Parse(File.ReadAllText(_path),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            foreach (var section in doc.RootElement.EnumerateObject())
            {
                if (!section.NameEquals("Features") && !section.Name.Equals("features", StringComparison.OrdinalIgnoreCase)) continue;
                var read = section.Value.Deserialize<FeatureOptions>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (read is not null) return read;
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException)
        {
            _log.Write(LogLevel.Warn, $"{_path} not read, feature flags stay at their defaults: {ex.Message}");
        }
        return options;
    }
}
