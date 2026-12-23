using Sholto.App.GpuPack;

namespace Sholto.App.Setup.Gpu;

public sealed class GpuPackStatus(GpuPackManifest manifest, IGpuPackFolder folder, IGpuDriverProbe driver) : IGpuPackStatus
{
    private readonly GpuPackManifest _manifest = manifest;
    private readonly IGpuPackFolder _folder = folder;
    private readonly IGpuDriverProbe _driver = driver;

    public string Status()
    {
        var version = _driver.MajorVersion();
        if (version is null) return "no NVIDIA GPU driver";
        if (version < _manifest.MinDriverMajor) return $"NVIDIA driver {version} is older than {_manifest.MinDriverMajor}";
        return _folder.InstalledId == _manifest.Id ? $"GPU pack installed ({_manifest.Id})" : "GPU pack not installed";
    }
}
