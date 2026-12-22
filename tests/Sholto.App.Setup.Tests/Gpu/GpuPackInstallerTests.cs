using Sholto.App.GpuPack;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Cleanup;
using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Gpu;

/// <summary>The installer against the real pins (<c>gpu-pack.json</c>), a downloader that serves zips built here, and
/// the real <see cref="ZipEntryExtractor"/>.</summary>
public sealed class GpuPackInstallerTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly GpuPackManifest _manifest =
        new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read());
    private readonly ScriptedDownloader _downloader = new();
    private readonly RecordingConsole _console = new();
    private readonly RecordingProcessRunner _runner = new();

    public GpuPackInstallerTests() => Driver("580.95.05\n");

    public void Dispose() => _temp.Dispose();

    private string Target => Path.Combine(_temp.Path, "sholto", "gpu");

    private GpuPackPlatform Linux => _manifest.Linux;

    private GpuPackInstaller Installer() =>
        new(_manifest, new GpuPackFolder(Linux, Target), new NvidiaSmiDriverProbe(_runner, new SetupOptions()),
            _downloader, new ZipEntryExtractor(new GlobRegexFactory()), new ScratchCleaner(), _console);

    private string Status() =>
        new GpuPackStatus(_manifest, new GpuPackFolder(Linux, Target), new NvidiaSmiDriverProbe(_runner, new SetupOptions())).Status();

    private void Driver(string output) => _runner.Script("nvidia-smi", new ProcessResult(0, output));

    /// <summary>Serves the nupkg with every entry it should have, and each wheel with a library under the pattern's
    /// folder plus a header the pattern must not take.</summary>
    private void ServeTheWholePack()
    {
        _downloader.Serve(Linux.OnnxRuntime.Url,
            [.. Linux.OnnxRuntimeEntries.Select(e => (e, "ort " + e)), ("lib/netstandard2.0/Microsoft.ML.OnnxRuntime.dll", "managed")]);
        foreach (var wheel in Linux.Wheels) _downloader.Serve(wheel.Url, Wheel(wheel.Name));
    }

    private (string Path, string Content)[] Wheel(string name) =>
        [($"nvidia/cu13/lib/lib{name}.so.13", "lib " + name), ($"nvidia/cu13/include/{name}.h", "header")];

    private void OldPack(string id)
    {
        Directory.CreateDirectory(Target);
        File.WriteAllText(Path.Combine(Target, "PACK-ID"), id);
        File.WriteAllText(Path.Combine(Target, Linux.ProviderLibrary), "old provider");
        File.WriteAllText(Path.Combine(Target, "libcudart.so.12"), "old cudart");
    }

    private Dictionary<string, string> Snapshot(string folder) =>
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(folder, f), File.ReadAllText);

    private void AssertNothingLeftBeside()
    {
        var parent = Path.GetDirectoryName(Target)!;
        if (!Directory.Exists(parent)) return;
        Assert.Empty(Directory.GetDirectories(parent, "gpu-stage-*"));
        Assert.Empty(Directory.GetDirectories(parent, "gpu-download-*"));
        Assert.Empty(Directory.GetDirectories(parent, "gpu-old-*"));
    }

    [Fact]
    public async Task Skip_says_so_and_downloads_nothing()
    {
        var outcome = await Installer().InstallAsync(skip: true, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Skipped, outcome);
        Assert.Equal(["info: GPU pack skipped (--no-gpu)"], _console.Lines);
        Assert.Empty(_downloader.Destinations);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public async Task No_driver_stays_on_the_cpu()
    {
        _runner.Missing("nvidia-smi");

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Skipped, outcome);
        Assert.Equal(["info: No NVIDIA GPU driver found — stems will be separated on the CPU (the GPU pack is optional)."], _console.Lines);
        Assert.Empty(_downloader.Destinations);
    }

    [Fact]
    public async Task An_old_driver_stays_on_the_cpu()
    {
        Driver("575.64.03\n");

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Skipped, outcome);
        Assert.Equal(["info: NVIDIA driver 575 is older than 580 (CUDA 13) — stems will be separated on the CPU."], _console.Lines);
        Assert.Empty(_downloader.Destinations);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task An_old_script_pack_is_already_installed(string ending)
    {
        OldPack(_manifest.Id + ending);

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.AlreadyInstalled, outcome);
        Assert.Equal([$"ok: GPU pack already installed ({Target})"], _console.Lines);
        Assert.Empty(_downloader.Destinations);
    }

    [Fact]
    public async Task A_fresh_install_lands_flat_with_the_marker()
    {
        ServeTheWholePack();

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Installed, outcome);
        var expected = Linux.OnnxRuntimeEntries.Select(Path.GetFileName)
            .Concat(Linux.Wheels.Select(w => $"lib{w.Name}.so.13"))
            .Append("PACK-ID")
            .Order(StringComparer.Ordinal);
        Assert.Equal(expected, Directory.GetFiles(Target).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Empty(Directory.GetDirectories(Target));
        Assert.Equal(_manifest.Id + "\n", File.ReadAllText(Path.Combine(Target, "PACK-ID")));
        Assert.Equal(_manifest.Id, new GpuPackFolder(Linux, Target).InstalledId);
        Assert.Equal("info: Installing the GPU pack (about 2 GB: ONNX Runtime CUDA provider, CUDA 13 and cuDNN 9, fetched from NVIDIA's and Microsoft's own feeds)...", _console.Lines[0]);
        Assert.Equal($"ok: GPU pack installed at {Target}", _console.Lines[^1]);
        AssertNothingLeftBeside();
    }

    [Fact]
    public async Task It_replaces_an_older_pack()
    {
        OldPack("ort-1.22.0+cuda-12.9+cudnn-9.10");
        ServeTheWholePack();

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Installed, outcome);
        Assert.False(File.Exists(Path.Combine(Target, "libcudart.so.12")));
        Assert.Equal(_manifest.Id, new GpuPackFolder(Linux, Target).InstalledId);
        AssertNothingLeftBeside();
    }

    [Fact]
    public async Task It_stages_beside_the_target()
    {
        ServeTheWholePack();

        await Installer().InstallAsync(skip: false, CancellationToken.None);

        var parent = Path.GetDirectoryName(Target)!;
        Assert.Equal(1 + Linux.Wheels.Count, _downloader.Destinations.Count);
        Assert.All(_downloader.Destinations, d =>
        {
            var folder = Path.GetDirectoryName(d)!;
            Assert.Equal(parent, Path.GetDirectoryName(folder));
            Assert.StartsWith("gpu-download-", Path.GetFileName(folder));
        });
    }

    [Fact]
    public async Task A_checksum_failure_mid_pack_leaves_the_old_pack_and_no_staging()
    {
        OldPack("ort-1.22.0+cuda-12.9+cudnn-9.10\n");
        var before = Snapshot(Target);
        ServeTheWholePack();
        var fifth = Linux.Wheels[3]; // the nupkg is the 1st file
        _downloader.Fail(fifth.Url);

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Failed, outcome);
        Assert.Equal(before, Snapshot(Target));
        Assert.Contains($"warn: GPU pack: {fifth.Name} failed — stems stay on the CPU", _console.Lines);
        Assert.Equal(5, _downloader.Destinations.Count);
        AssertNothingLeftBeside();
    }

    [Fact]
    public async Task A_wheel_with_no_matching_library_fails_and_writes_no_marker()
    {
        ServeTheWholePack();
        var cudnn = Linux.Wheels[^1];
        _downloader.Serve(cudnn.Url, ("nvidia/cu13/include/x.h", "header"));

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Failed, outcome);
        Assert.False(Directory.Exists(Target));
        Assert.Null(new GpuPackFolder(Linux, Target).InstalledId);
        Assert.Contains($"warn: GPU pack: {cudnn.Name} failed — stems stay on the CPU", _console.Lines);
        AssertNothingLeftBeside();
    }

    [Fact]
    public async Task A_nupkg_missing_an_entry_fails()
    {
        ServeTheWholePack();
        _downloader.Serve(Linux.OnnxRuntime.Url,
            [.. Linux.OnnxRuntimeEntries.Where(e => !e.EndsWith(Linux.ProviderLibrary, StringComparison.Ordinal)).Select(e => (e, "ort"))]);

        var outcome = await Installer().InstallAsync(skip: false, CancellationToken.None);

        Assert.Equal(GpuPackOutcome.Failed, outcome);
        Assert.False(Directory.Exists(Target));
        Assert.Contains($"warn: GPU pack: {Linux.OnnxRuntime.Name} failed — stems stay on the CPU", _console.Lines);
        Assert.Single(_downloader.Destinations);
        AssertNothingLeftBeside();
    }

    [Fact]
    public async Task Cancelling_cleans_up_and_rethrows()
    {
        ServeTheWholePack();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Installer().InstallAsync(skip: false, cancelled.Token));

        Assert.False(Directory.Exists(Target));
        AssertNothingLeftBeside();
    }

    [Fact]
    public void Status_names_each_state()
    {
        _runner.Missing("nvidia-smi");
        Assert.Equal("no NVIDIA GPU driver", Status());

        Driver("575.64.03\n");
        Assert.Equal("NVIDIA driver 575 is older than 580", Status());

        Driver("580.95.05\n");
        Assert.Equal("GPU pack not installed", Status());

        OldPack(_manifest.Id + "\r\n");
        Assert.Equal($"GPU pack installed ({_manifest.Id})", Status());
    }
}
