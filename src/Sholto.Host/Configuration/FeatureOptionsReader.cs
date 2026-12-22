using System.Text.Json;
using Sholto.Data.Logging;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Host.Configuration;

/// <summary>Reads the <see cref="FeatureOptions"/> from the <c>Features</c> section of the user's
/// <c>settings.json</c>, so a flag flips without a rebuild. A missing or malformed file leaves every flag
/// at its default.</summary>
public sealed class FeatureOptionsReader(ILogFactory logs, IFeatureOptionsFactory factory, string path) : IFeatureOptionsReader
{
    private readonly ILog _log = logs.Create("Features");
    private readonly IFeatureOptionsFactory _factory = factory;
    private readonly string _path = path;

    public FeatureOptions Read()
    {
        try
        {
            if (File.Exists(_path)) return _factory.Create(File.ReadAllText(_path));
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException)
        {
            _log.Write(LogLevel.Warn, $"{_path} not read, feature flags stay at their defaults: {ex.Message}");
        }
        return new FeatureOptions();
    }
}
