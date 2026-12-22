namespace Sholto.TestSupport.Platform.Repository;

/// <summary>The repository the tests were built from: the nearest folder above the test binaries that holds
/// Sholto.slnx.</summary>
public sealed class RepoFolder
{
    public RepoFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(System.IO.Path.Combine(folder.FullName, "Sholto.slnx")))
            folder = folder.Parent;
        Path = folder?.FullName
            ?? throw new DirectoryNotFoundException($"Sholto.slnx not found in or above {AppContext.BaseDirectory}.");
    }

    public string Path { get; }

    /// <summary>The full path of a file or folder named by its parts from the repository root.</summary>
    public string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);
}
