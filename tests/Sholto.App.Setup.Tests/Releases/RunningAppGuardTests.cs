using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class RunningAppGuardTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "Sholto");
    private static readonly string App = Path.Combine(Root, "app");

    private static readonly InstallLayout Layout = new(Root, App, Path.Combine(Root, ".version"),
        Path.Combine(App, "Sholto.exe"), Path.Combine(App, "sholto-setup.exe"), ReplaceWholeAppDir: true);

    private sealed class FixedProcessList(params string[] paths) : IProcessList
    {
        private readonly string[] _paths = paths;

        public string? AskedFor { get; private set; }

        public IReadOnlyList<string> PathsOf(string processName)
        {
            AskedFor = processName;
            return _paths;
        }
    }

    [Fact]
    public void A_sholto_under_the_app_folder_is_running()
    {
        var processes = new FixedProcessList(Path.Combine(App, "Sholto.exe"));

        Assert.True(new RunningAppGuard(processes, windows: false).IsRunningFrom(Layout));
        Assert.Equal("Sholto", processes.AskedFor);
    }

    [Fact]
    public void A_sholto_elsewhere_does_not_count()
    {
        var processes = new FixedProcessList(Path.Combine(Path.GetTempPath(), "dev", "Sholto.exe"),
            Path.Combine(Root, "app-old", "Sholto.exe"));

        Assert.False(new RunningAppGuard(processes, windows: false).IsRunningFrom(Layout));
    }

    [Fact]
    public void No_sholto_is_not_running()
    {
        Assert.False(new RunningAppGuard(new FixedProcessList(), windows: false).IsRunningFrom(Layout));
    }

    [LinuxOnlyFact("symbolic links to folders need no privilege on Linux only")]
    public void A_sholto_running_through_a_linked_install_folder_is_running()
    {
        // ~/sholto as a link to a folder on another drive: the process reports the link's target.
        using var temp = new TempFolder();
        var real = Directory.CreateDirectory(Path.Combine(temp.Path, "data", "sholto")).FullName;
        var link = Path.Combine(temp.Path, "home", "sholto");
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        Directory.CreateSymbolicLink(link, real);
        var layout = new InstallLayout(link, link, Path.Combine(link, ".version"), Path.Combine(link, "Sholto"),
            Path.Combine(link, "sholto-setup"), ReplaceWholeAppDir: false);

        var guard = new RunningAppGuard(new FixedProcessList(Path.Combine(real, "Sholto")), windows: false);

        Assert.True(guard.IsRunningFrom(layout));
        Assert.False(new RunningAppGuard(new FixedProcessList(Path.Combine(temp.Path, "data", "Sholto")), windows: false)
            .IsRunningFrom(layout));
    }

    [Fact]
    public void Windows_path_comparison_ignores_case()
    {
        var path = Path.Combine(App, "Sholto.exe").ToUpperInvariant();

        Assert.True(new RunningAppGuard(new FixedProcessList(path), windows: true).IsRunningFrom(Layout));
        Assert.False(new RunningAppGuard(new FixedProcessList(path), windows: false).IsRunningFrom(Layout));
    }
}
