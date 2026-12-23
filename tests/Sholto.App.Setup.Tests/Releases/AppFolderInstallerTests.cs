using System.Runtime.Versioning;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Cleanup;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class AppFolderInstallerTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingConsole _console = new();
    private readonly FakeDownloader _downloader = new();

    public void Dispose() => _temp.Dispose();

    /// <summary>"Downloads" by writing the archive bytes the test gave it, or fails when there are none.</summary>
    private sealed class FakeDownloader : IVerifiedDownloader
    {
        public byte[]? Archive { get; set; }

        public string? Destination { get; private set; }

        public Task<bool> DownloadAsync(Uri url, string? sha256, string destination, CancellationToken ct)
        {
            Destination = destination;
            if (Archive is null) return Task.FromResult(false);
            File.WriteAllBytes(destination, Archive);
            return Task.FromResult(true);
        }
    }

    /// <summary>Stands in for the real extractor with the framework's own unpacker.</summary>
    private sealed class FrameworkTarGz : ITarGzExtractor
    {
        public void ExtractAll(string archivePath, string folder)
        {
            using var file = File.OpenRead(archivePath);
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            TarFile.ExtractToDirectory(gzip, folder, overwriteFiles: true);
        }
    }

    private AppFolderInstaller Installer() =>
        new(_downloader, new FrameworkTarGz(), new InstalledVersion(), new ScratchCleaner(), _console, new SetupOptions());

    private InstallLayout LinuxLayout()
    {
        var root = Path.Combine(_temp.Path, "sholto");
        return new InstallLayout(root, root, Path.Combine(root, ".version"), Path.Combine(root, "Sholto"),
            Path.Combine(root, "sholto-setup"));
    }

    private static readonly ReleaseAsset LinuxAsset =
        new("v1.5.0", new Uri("https://example.test/v1.5.0/sholto-linux-x64.tar.gz"), null);

    private static byte[] TarGz(UnixFileMode mode, params (string Name, string Text)[] entries)
    {
        using var memory = new MemoryStream();
        using (var gzip = new GZipStream(memory, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip))
        {
            foreach (var (name, text) in entries)
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                {
                    Mode = mode,
                    DataStream = new MemoryStream(Encoding.UTF8.GetBytes(text)),
                });
            }
        }

        return memory.ToArray();
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string[] Leftovers(string root) =>
        Directory.EnumerateFileSystemEntries(root)
            .Select(Path.GetFileName)
            .Where(name => name!.StartsWith("app-new-", StringComparison.Ordinal))
            .Select(name => name!)
            .ToArray();

    [Fact]
    public async Task Linux_unpacks_over_and_keeps_other_files()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        Write(Path.Combine(layout.Root, "models", "beat.sbm"), "old");
        Write(Path.Combine(layout.Root, "notes.txt"), "mine");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite,
            ("Sholto", "new"), ("models/beat.sbm", "new"), ("sholto-stems", "new"));

        Assert.True(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.Equal("new", File.ReadAllText(layout.AppExecutable));
        Assert.Equal("new", File.ReadAllText(Path.Combine(layout.Root, "models", "beat.sbm")));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(layout.Root, "notes.txt")));
        Assert.Empty(Leftovers(layout.Root));
        Assert.False(File.Exists(_downloader.Destination));
        Assert.EndsWith(".tar.gz", _downloader.Destination, StringComparison.Ordinal);
    }

    [LinuxOnlyFact("POSIX rename semantics and file modes")]
    [SupportedOSPlatform("linux")]
    public async Task Linux_replaces_files_by_rename_and_restores_the_execute_bit()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite,
            ("Sholto", "new"), ("sholto-stems", "new"), ("sholto-setup", "new"), ("sholto-mcp", "new"), ("README.md", "new"));

        // A running program holds its file open: a rename leaves it its bytes, a copy over would not.
        using (var running = new FileStream(layout.AppExecutable, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            Assert.True(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));
            using var reader = new StreamReader(running);
            Assert.Equal("old", reader.ReadToEnd());
        }

        Assert.Equal("new", File.ReadAllText(layout.AppExecutable));
        foreach (var name in new[] { "Sholto", "sholto-stems", "sholto-setup", "sholto-mcp" })
            Assert.True(File.GetUnixFileMode(Path.Combine(layout.Root, name)).HasFlag(UnixFileMode.UserExecute), name);
        Assert.False(File.GetUnixFileMode(Path.Combine(layout.Root, "README.md")).HasFlag(UnixFileMode.UserExecute));
    }

    [Fact]
    public async Task Linux_removes_the_retired_scripts()
    {
        var layout = LinuxLayout();
        Write(Path.Combine(layout.Root, "install-deps.sh"), "old pins");
        Write(Path.Combine(layout.Root, "sholto-deps.sh"), "old pins");
        Write(Path.Combine(layout.Root, "get-sholto.sh"), "old");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite, ("Sholto", "new"));

        Assert.True(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.False(File.Exists(Path.Combine(layout.Root, "install-deps.sh")));
        Assert.False(File.Exists(Path.Combine(layout.Root, "sholto-deps.sh")));
        Assert.False(File.Exists(Path.Combine(layout.Root, "get-sholto.sh")));
    }

    [Fact]
    public async Task An_archive_without_Sholto_is_refused()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        File.WriteAllText(Path.Combine(layout.Root, ".version"), "v1.4.2\n");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite, ("nested/Sholto", "new"));

        Assert.False(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.Equal("old", File.ReadAllText(layout.AppExecutable));
        Assert.Equal("v1.4.2\n", File.ReadAllText(layout.VersionFile));
        Assert.Contains("warn: the release archive has no Sholto at its root", _console.Lines);
        Assert.Empty(Leftovers(layout.Root));
    }

    [Fact]
    public async Task A_broken_archive_is_refused()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        _downloader.Archive = Encoding.UTF8.GetBytes("not a tarball");

        Assert.False(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.Equal("old", File.ReadAllText(layout.AppExecutable));
        Assert.Contains(_console.Lines, line => line.StartsWith("warn: the release archive could not be unpacked", StringComparison.Ordinal));
        Assert.Empty(Leftovers(layout.Root));
    }

    [Fact]
    public async Task The_version_file_is_removed_before_the_app_changes()
    {
        var linux = LinuxLayout();
        Write(linux.VersionFile, "v1.4.2");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite, ("Sholto", "new"));
        Assert.True(await Installer().InstallAsync(LinuxAsset, linux, CancellationToken.None));
        Assert.False(File.Exists(linux.VersionFile));
    }

    [Fact]
    public async Task A_failed_download_touches_nothing()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        Write(layout.VersionFile, "v1.4.2");
        _downloader.Archive = null;

        Assert.False(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.Equal("old", File.ReadAllText(layout.AppExecutable));
        Assert.Equal("v1.4.2", File.ReadAllText(layout.VersionFile));
        Assert.Empty(Leftovers(layout.Root));
        Assert.Contains("warn: could not download v1.5.0 - nothing was changed", _console.Lines);
    }

    /// <summary>The whole path: GitHub's release answer, the real download, the install.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_archive_is_checked_against_the_checksum_GitHub_publishes(bool genuine)
    {
        const string url = "https://example.test/v1.5.0/sholto-linux-x64.tar.gz";
        var options = new SetupOptions();
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        var published = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite, ("Sholto", "new"));
        var served = genuine ? published : TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite, ("Sholto", "tampered"));
        var handler = new StubHttpHandler();
        handler.Add(options.ReleasesApi + "/latest", $$"""
            {
              "tag_name": "v1.5.0",
              "assets": [
                { "name": "{{options.LinuxArchive}}", "browser_download_url": "{{url}}",
                  "digest": "sha256:{{Convert.ToHexStringLower(SHA256.HashData(published))}}" }
              ]
            }
            """);
        handler.Add(url, served);
        var http = new HttpClient(handler);
        var asset = await new GitHubReleaseFinder(http, _console, new ReleaseAssetFactory(), options).FindAsync(null, CancellationToken.None);
        var installer = new AppFolderInstaller(new VerifiedDownloader(http, new ScratchCleaner(), _console, options),
            new FrameworkTarGz(), new InstalledVersion(), new ScratchCleaner(), _console, options);

        var installed = await installer.InstallAsync(asset!, layout, CancellationToken.None);

        Assert.Equal(genuine ? "new" : "old", File.ReadAllText(layout.AppExecutable));
        Assert.Equal(genuine, installed);
        Assert.Equal(!genuine, _console.Lines.Any(l => l.StartsWith("warn: checksum mismatch", StringComparison.Ordinal)));
        Assert.Empty(Leftovers(layout.Root));
    }
}
