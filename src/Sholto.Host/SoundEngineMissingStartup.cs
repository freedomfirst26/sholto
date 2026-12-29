using Avalonia.Controls.ApplicationLifetimes;
using Sholto.Interface.MainUI.Lifecycle;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Host;

/// <summary>Started instead of the app when the sound engine cannot be used: one window that says so, and a failing
/// exit code. No database, no controller.</summary>
public sealed class SoundEngineMissingStartup(IThemeStackFactory themes, IThemeBrushesFactory brushes) : IApplicationStartup
{
    private const string Theme = "Classic";
    private const int FailedExitCode = 1;

    private readonly IThemeStackFactory _themes = themes;
    private readonly IThemeBrushesFactory _brushes = brushes;

    public void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        desktop.Exit += (_, e) => e.ApplicationExitCode = FailedExitCode;
        desktop.MainWindow = new SoundEngineMissingWindow(_brushes.Create(_themes.Build().Catalog.ByName(Theme)));
    }
}
