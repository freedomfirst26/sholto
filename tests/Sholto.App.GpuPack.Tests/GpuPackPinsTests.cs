using System.Text.RegularExpressions;
using System.Xml.Linq;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.App.GpuPack.Tests;

/// <summary>Pins the real embedded <c>gpu-pack.json</c>: the facts the installer, the stem worker and the beat tracker all
/// depend on, so a bump that forgets one of them fails here instead of on a user's machine.</summary>
public sealed partial class GpuPackPinsTests
{
    private readonly GpuPackManifest _manifest = new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read());

    [Fact]
    public void The_id_is_built_from_the_versions_and_is_the_one_installed_packs_carry()
    {
        var cuda = Version("nvidia-cuda-runtime");
        var cudnn = Version("nvidia-cudnn-cu13");

        Assert.Equal($"ort-{_manifest.OnnxRuntimeVersion}+cuda-{cuda}+cudnn-{cudnn}", _manifest.Id);
        Assert.Equal("ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40", _manifest.Id);
    }

    [Fact]
    public void The_wheels_pin_every_component_and_nothing_else()
    {
        var components = _manifest.Components.Select(c => c.Name).ToList();

        Assert.Equal(components, _manifest.Linux.Wheels.Select(w => w.Name).ToList());
        Assert.Equal(
            ["nvidia-cuda-runtime", "nvidia-nvjitlink", "nvidia-cublas", "nvidia-cufft", "nvidia-curand", "nvidia-cudnn-cu13"],
            components);
    }

    [Fact]
    public void Every_wheel_url_names_its_component_version()
    {
        foreach (var wheel in _manifest.Linux.Wheels)
            Assert.Contains($"-{Version(wheel.Name)}-", FileName(wheel.Url));
        Assert.EndsWith($".{_manifest.OnnxRuntimeVersion}.nupkg", _manifest.Linux.OnnxRuntime.Url.AbsoluteUri);
    }

    [Fact]
    public void Every_wheel_is_for_x86_64_linux()
    {
        Assert.All(_manifest.Linux.Wheels, w => Assert.Contains("x86_64", FileName(w.Url)));
        Assert.Contains("gpu.linux", _manifest.Linux.OnnxRuntime.Url.AbsoluteUri);
    }

    [Fact]
    public void Every_checksum_is_64_lowercase_hex()
    {
        var downloads = _manifest.Linux.Wheels.Append(_manifest.Linux.OnnxRuntime).ToList();

        Assert.Equal(7, downloads.Count);
        Assert.All(downloads, d => Assert.Matches(Sha256(), d.Sha256));
    }

    [Fact]
    public void The_onnx_runtime_package_references_equal_the_pack_version()
    {
        var root = new RepoFolder().Path;
        var projects = new[]
        {
            Path.Combine(root, "src", "Sholto.StemWorker", "Sholto.StemWorker.csproj"),
            Path.Combine(root, "src", "Sholto.App.BeatTracking", "Sholto.App.BeatTracking.csproj"),
        };

        foreach (var project in projects)
        {
            var references = XDocument.Load(project).Descendants("PackageReference")
                .Where(r => ((string?)r.Attribute("Include"))?.StartsWith("Microsoft.ML.OnnxRuntime", StringComparison.Ordinal) == true)
                .ToList();
            Assert.NotEmpty(references);
            Assert.All(references, r => Assert.Equal(_manifest.OnnxRuntimeVersion, (string?)r.Attribute("Version")));
        }
    }

    [Fact]
    public void The_minimum_driver_is_580()
    {
        Assert.Equal(580, _manifest.MinDriverMajor);
    }

    [Fact]
    public void The_labels_name_the_pinned_major_versions()
    {
        Assert.Equal($"CUDA {Version("nvidia-cuda-runtime").Split('.')[0]}", _manifest.CudaLabel);
        Assert.Equal($"cuDNN {Version("nvidia-cudnn-cu13").Split('.')[0]}", _manifest.CudnnLabel);
        Assert.Equal("2 GB", _manifest.DownloadSize);
    }

    [Fact]
    public void A_missing_key_is_invalid_data()
    {
        Assert.Throws<InvalidDataException>(() => new GpuPackManifestFactory().Create("""{ "id": "x" }"""));
    }

    private string Version(string component) => _manifest.Components.Single(c => c.Name == component).Version;

    private string FileName(Uri url) => url.Segments[^1];

    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex Sha256();
}
