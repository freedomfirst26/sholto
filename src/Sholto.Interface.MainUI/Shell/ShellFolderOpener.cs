using System.Diagnostics;

namespace Sholto.Interface.MainUI.Shell;

/// <summary>See <see cref="IFolderOpener"/>: <c>xdg-open</c> on Linux, <c>explorer.exe</c> on Windows, <c>open</c> on
/// macOS, started without a shell and not waited for.</summary>
public sealed class ShellFolderOpener : IFolderOpener
{
    private const string LinuxOpener = "xdg-open";
    private const string WindowsOpener = "explorer.exe";
    private const string MacOpener = "open";

    public bool Open(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var start = new ProcessStartInfo(Opener()) { UseShellExecute = false };
            start.ArgumentList.Add(folder);
            using var process = Process.Start(start);
            return process is not null;
        }
        // No file manager, no opener installed, or a folder that cannot be made: the caller says so.
        catch (Exception)
        {
            return false;
        }
    }

    private string Opener() =>
        OperatingSystem.IsWindows() ? WindowsOpener : OperatingSystem.IsMacOS() ? MacOpener : LinuxOpener;
}
