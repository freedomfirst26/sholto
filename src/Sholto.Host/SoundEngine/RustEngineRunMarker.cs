using Sholto.Data.Logging;
using Sholto.Host.Crash;

namespace Sholto.Host.SoundEngine;

/// <summary>See <see cref="IRustEngineRunMarker"/>: an empty file beside the logs.</summary>
public sealed class RustEngineRunMarker(ICrashLogLocator logsFolder, ILog log) : IRustEngineRunMarker
{
    private const string FileName = "rust-sound-engine-last-run";

    private readonly string _folder = logsFolder.LogsFolder;
    private readonly ILog _log = log;

    public bool IsSet => File.Exists(Path.Combine(_folder, FileName));

    public void Set()
    {
        try
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllBytes(Path.Combine(_folder, FileName), []);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.Warn($"could not note that the Rust engine is in use, so a crash will not be fallen back from: {e.Message}");
        }
    }

    public void Clear()
    {
        try
        {
            var path = Path.Combine(_folder, FileName);
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.Warn($"could not remove the Rust engine's note: {e.Message}");
        }
    }
}
