using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Sholto.Interface.MainUI.Theming;
using Sholto.TestSupport.Logging;
using Sholto.Interface.MainUI.Tests.HeadlessWindows;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>A headless window wearing the first bundled theme's brushes, as the real window does, so
/// <c>{DynamicResource Sholto…}</c> resolves; it lays out on demand and saves frames under <c>TestResults/tour/</c>.</summary>
internal sealed class TourTestWindow
{
    public TourTestWindow(double width, double height, Control content)
    {
        AvaloniaTestApp.EnsureStarted();
        var theme = new ThemeStackFactory(new RecordingLogFactory()).Build().Catalog.All[0];
        Window = new Window { Width = width, Height = height };
        Window.Resources.MergedDictionaries.Add(new ThemeBrushesFactory().Create(theme));
        Window.Content = content;
        Window.Show();
        Settle();
    }

    public Window Window { get; }

    /// <summary>Runs layout and the dispatcher until the window is still.</summary>
    public void Settle() => Window.Settle();

    /// <summary>Saves the settled frame and returns it.</summary>
    public WriteableBitmap Save(string name)
    {
        Settle();
        var frame = Window.CaptureRenderedFrame()!;
        frame.Save(Path.Combine(OutputFolder(), name));
        return frame;
    }

    public void Close() => Window.Close();

    private string OutputFolder()
    {
        var folder = new RepoFolder().Combine("TestResults", "tour");
        Directory.CreateDirectory(folder);
        return folder;
    }
}
