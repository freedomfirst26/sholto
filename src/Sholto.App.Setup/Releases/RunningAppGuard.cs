namespace Sholto.App.Setup.Releases;

/// <summary>Looks for a running Sholto whose executable sits under the app folder. Paths compare without case on
/// Windows (<paramref name="windows"/>), with case elsewhere. A running process reports its real path (Linux reads it
/// from <c>/proc/&lt;pid&gt;/exe</c>, links resolved), so the app folder is compared both as given and with every
/// symbolic link in it resolved: <c>~/sholto</c> may be a link to a folder on another drive.</summary>
public sealed class RunningAppGuard(IProcessList processes, bool windows) : IRunningAppGuard
{
    private readonly IProcessList _processes = processes;
    private readonly StringComparison _comparison = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public bool IsRunningFrom(InstallLayout layout)
    {
        var name = Path.GetFileNameWithoutExtension(layout.AppExecutable);
        var given = Path.GetFullPath(layout.AppDir);
        var folders = new[] { Folder(given), Folder(RealPath(given)) };
        return _processes.PathsOf(name)
            .Select(Path.GetFullPath)
            .Any(path => folders.Any(folder => path.StartsWith(folder, _comparison)));
    }

    private string Folder(string path) => Path.TrimEndingDirectorySeparator(path) + Path.DirectorySeparatorChar;

    /// <summary>The path with each symbolic link along it replaced by its final target. A part that does not exist,
    /// or a link that cannot be resolved, is kept as written.</summary>
    private string RealPath(string fullPath)
    {
        var root = Path.GetPathRoot(fullPath) ?? "";
        var current = root;
        foreach (var part in fullPath[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, part);
            try
            {
                var entry = new DirectoryInfo(current);
                if (entry.LinkTarget is not null && entry.ResolveLinkTarget(returnFinalTarget: true) is { } target)
                    current = target.FullName;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A link loop or an unreadable link: keep the path as written.
            }
        }

        return current;
    }
}
