using System.Diagnostics;

namespace Sholto.App.Setup.Releases;

/// <summary>Starts Sholto and does not wait for it.</summary>
public sealed class AppLauncher : IAppLauncher
{
    public void Launch(InstallLayout layout)
    {
        var start = new ProcessStartInfo(layout.AppExecutable)
        {
            WorkingDirectory = layout.AppDir,
            UseShellExecute = false,
        };
        using var process = Process.Start(start);
    }
}
