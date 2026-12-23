using Sholto.TestSupport.Platform.Repository;

namespace Sholto.Architecture.Tests;

/// <summary>Finds the repo's C# files under src/, tests/ and tools/, starting from the folder that holds Sholto.slnx.</summary>
public sealed class SourceFiles
{
    private static readonly string[] SkippedFolders = ["bin", "obj", "Migrations"];

    /// <summary>The repo root: the nearest folder above the test's base directory that holds Sholto.slnx.</summary>
    public string RepoRoot() => new RepoFolder().Path;

    /// <summary>Every src/**/*.cs file, leaving out bin and obj, Migrations folders and *.axaml.cs code-behind.</summary>
    public IReadOnlyList<string> All() => Under("src");

    /// <summary>The same scan over one top-level folder: "src", "tests" or "tools".</summary>
    public IReadOnlyList<string> Under(string area)
    {
        var root = Path.Combine(RepoRoot(), area);
        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(".axaml.cs", StringComparison.Ordinal))
            .Where(path => !Path.GetRelativePath(root, path)
                .Split(Path.DirectorySeparatorChar)
                .SkipLast(1)
                .Any(part => SkippedFolders.Contains(part, StringComparer.Ordinal)))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();
    }
}
