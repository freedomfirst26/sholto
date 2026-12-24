using Sholto.App.ExternalTools.Discovery;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Cleanup;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Releases;

/// <summary>Downloads the release archive beside the app folder, checks it against the published SHA-256, unpacks it into a stage folder there (the same
/// volume, so every final step is a rename), checks it holds Sholto, then puts it in place: each file
/// is renamed over its old copy (safe for a running executable; never copied over) and the scripts older releases shipped are removed. The stage and the download are always deleted.</summary>
public sealed class AppFolderInstaller(IVerifiedDownloader downloader, ITarGzExtractor tar,
    IInstalledVersion version, IScratchCleaner cleaner, ISetupConsole console, SetupOptions options) : IAppFolderInstaller
{
    private const string StagePrefix = "app-new-";
    private const string TarGzExtension = ".tar.gz";
    private const UnixFileMode Executable =
        UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private readonly IVerifiedDownloader _downloader = downloader;
    private readonly ITarGzExtractor _tar = tar;
    private readonly IInstalledVersion _version = version;
    private readonly IScratchCleaner _cleaner = cleaner;
    private readonly ISetupConsole _console = console;
    private readonly SetupOptions _options = options;

    public async Task<bool> InstallAsync(ReleaseAsset asset, InstallLayout layout, CancellationToken ct)
    {
        Directory.CreateDirectory(layout.Root);
        var stage = Path.Combine(layout.Root, StagePrefix + Guid.NewGuid().ToString("N"));
        var download = stage + TarGzExtension;

        try
        {
            if (asset.Sha256 is null) _console.Warn($"no checksum is published for {asset.Tag} - the download cannot be checked");
            if (!await _downloader.DownloadAsync(asset.Url, asset.Sha256, download, ct))
            {
                _console.Warn($"could not download {asset.Tag} - nothing was changed");
                return false;
            }

            if (!Unpack(download, stage)) return false;

            if (!File.Exists(Path.Combine(stage, Path.GetFileName(layout.AppExecutable))))
            {
                _console.Warn("the release archive has no Sholto at its root");
                return false;
            }

            // From here the old app changes: an interrupted update must be redone by the next run.
            _version.Clear(layout);
            return Overlay(stage, layout);
        }
        finally
        {
            Report(download, _cleaner.DeleteFile(download));
            Report(stage, _cleaner.DeleteFolder(stage));
        }
    }

    private bool Unpack(string download, string stage)
    {
        try
        {
            Directory.CreateDirectory(stage);
            _tar.ExtractAll(download, stage);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _console.Warn($"the release archive could not be unpacked: {ex.Message}");
            return false;
        }
    }

    /// <summary>Every staged file is renamed onto its target (the user's own files in the folder stay), the
    /// executables get their execute bit back if the archive lost it, and retired scripts go.</summary>
    private bool Overlay(string stage, InstallLayout layout)
    {
        try
        {
            foreach (var folder in Directory.EnumerateDirectories(stage, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(layout.AppDir, Path.GetRelativePath(stage, folder)));

            foreach (var file in Directory.EnumerateFiles(stage, "*", SearchOption.AllDirectories).ToList())
                File.Move(file, Path.Combine(layout.AppDir, Path.GetRelativePath(stage, file)), overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _console.Warn($"could not unpack into {layout.AppDir}: {ex.Message}");
            return false;
        }

        if (OperatingSystem.IsLinux())
        {
            foreach (var name in new[] { Path.GetFileName(layout.AppExecutable), ExternalToolNames.StemWorker,
                         Path.GetFileName(layout.SetupExecutable), ExternalToolNames.McpBridge })
            {
                var path = Path.Combine(layout.AppDir, name);
                if (File.Exists(path)) File.SetUnixFileMode(path, File.GetUnixFileMode(path) | Executable);
            }
        }

        foreach (var retired in _options.RetiredLinuxFiles)
            File.Delete(Path.Combine(layout.Root, retired));

        return true;
    }

    private void Report(string path, string? problem)
    {
        if (problem is not null) _console.Info($"could not remove {path}: {problem}");
    }
}
