namespace Sholto.App.Setup.Releases;

public interface IInstalledVersion
{
    string? Read(InstallLayout layout);

    void Write(InstallLayout layout, string tag);

    void Clear(InstallLayout layout);
}
