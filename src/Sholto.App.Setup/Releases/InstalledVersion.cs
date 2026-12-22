namespace Sholto.App.Setup.Releases;

public sealed class InstalledVersion : IInstalledVersion
{
    public string? Read(InstallLayout layout)
    {
        if (!File.Exists(layout.VersionFile)) return null;
        return File.ReadLines(layout.VersionFile).FirstOrDefault()?.Trim();
    }

    public void Write(InstallLayout layout, string tag) => File.WriteAllText(layout.VersionFile, tag + "\n");

    public void Clear(InstallLayout layout) => File.Delete(layout.VersionFile);
}
