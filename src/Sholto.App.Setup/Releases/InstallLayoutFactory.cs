using Sholto.App.ExternalTools;

namespace Sholto.App.Setup.Releases;

/// <summary>The install layout: <c>~/sholto</c>, unpacked over (the folder may hold the user's own files).</summary>
public sealed class InstallLayoutFactory(SetupOptions options, string userProfile) : IInstallLayoutFactory
{
    private const string AppName = "Sholto";

    private readonly SetupOptions _options = options;
    private readonly string _userProfile = userProfile;

    public InstallLayout Create(string? dir)
    {
        var root = dir is null ? Path.Combine(_userProfile, _options.LinuxInstallFolder) : Path.GetFullPath(dir);
        return new InstallLayout(root, root, Path.Combine(root, _options.VersionFileName),
            Path.Combine(root, AppName), Path.Combine(root, ExternalToolNames.Setup));
    }
}
