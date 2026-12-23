namespace Sholto.App.Setup.Releases;

/// <summary>Looks for a running Sholto whose executable sits under the app folder.</summary>
public sealed class RunningAppGuard(IProcessList processes) : IRunningAppGuard
{
    private readonly IProcessList _processes = processes;

    public bool IsRunningFrom(InstallLayout layout)
    {
        var name = Path.GetFileNameWithoutExtension(layout.AppExecutable);
        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(layout.AppDir)) + Path.DirectorySeparatorChar;
        return _processes.PathsOf(name).Any(path => Path.GetFullPath(path).StartsWith(folder, StringComparison.Ordinal));
    }
}
