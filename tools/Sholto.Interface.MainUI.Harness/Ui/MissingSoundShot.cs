using Avalonia.Headless;
using Avalonia.Threading;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Harness.Ui;

/// <summary>The missing-sound window stands alone, with no app behind it, so it is shown and captured on its own.</summary>
internal sealed class MissingSoundShot(IBenchHeadlessApp app, IThemeStackFactory themes, IThemeBrushesFactory brushes) : IMissingSoundShot
{
    private const string Theme = "Classic";

    private readonly IBenchHeadlessApp _app = app;
    private readonly IThemeStackFactory _themes = themes;
    private readonly IThemeBrushesFactory _brushes = brushes;

    public void Capture(string outPath)
    {
        _app.EnsureStarted();
        var window = new SoundEngineMissingWindow(_brushes.Create(_themes.Build().Catalog.ByName(Theme)));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        using var frame = window.CaptureRenderedFrame()
            ?? throw new InvalidOperationException("CaptureRenderedFrame returned null.");
        var fullPath = Path.GetFullPath(outPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        using (var file = File.Create(fullPath))
            frame.Save(file);
        window.Close();
    }
}
