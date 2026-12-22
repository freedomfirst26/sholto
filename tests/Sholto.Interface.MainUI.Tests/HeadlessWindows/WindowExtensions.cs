using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;

namespace Sholto.Interface.MainUI.Tests.HeadlessWindows;

internal static class WindowExtensions
{
    /// <summary>Runs layout and the dispatcher until the window is still.</summary>
    public static void Settle(this Window window)
    {
        for (var i = 0; i < 4; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
        Dispatcher.UIThread.RunJobs();
    }
}
