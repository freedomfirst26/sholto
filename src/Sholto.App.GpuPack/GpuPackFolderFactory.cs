namespace Sholto.App.GpuPack;

public sealed class GpuPackFolderFactory : IGpuPackFolderFactory
{
    /// <summary>The one variable that moves the pack folder, read by the installer, the stem worker and the beat tracker.</summary>
    public const string FolderVariable = "SHOLTO_GPU_DIR";

    private const string UserDataFolder = "sholto";
    private const string PackFolder = "gpu";

    public IGpuPackFolder Create() =>
        Create(new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read()));

    public IGpuPackFolder Create(GpuPackManifest manifest)
    {
        var overrideFolder = Environment.GetEnvironmentVariable(FolderVariable);
        var target = string.IsNullOrEmpty(overrideFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), UserDataFolder, PackFolder)
            : overrideFolder;
        return new GpuPackFolder(manifest.Linux, target);
    }
}
