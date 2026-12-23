using Avalonia;
using Avalonia.Headless;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>
/// Shared, thread-safe, once-only Avalonia headless bootstrap for tests.
///
/// <see cref="Sholto.Interface.MainUI.Theming.ThemeContext"/>'s constructor eagerly reads
/// <c>Themes.Classic</c>, which loads the bundled theme JSON via Avalonia's
/// <c>AssetLoader</c> — that requires a live (even if unstarted) Avalonia
/// application. <c>Themes</c> is a static class: its type initializer runs
/// exactly once per process and a failed run is cached forever (a thrown
/// static constructor makes every later access re-throw
/// <see cref="TypeInitializationException"/>, even from a test that set
/// Avalonia up correctly). xUnit runs test classes in parallel by default, so
/// every test that constructs a <c>ThemeContext</c> must call
/// <see cref="EnsureStarted"/> first — <see cref="Lazy{T}"/>'s default
/// thread-safety mode blocks concurrent callers until the first one finishes,
/// so there is no window where a second thread can reach
/// <c>Themes.Classic</c> before setup completes.
///
/// Avalonia 12 ties every <c>AvaloniaObject</c> to the thread that built it, and the headless platform no
/// longer treats every thread as the UI thread. Brushes and themes are shared between tests, so every test
/// must run on the one thread that owns <c>Dispatcher.UIThread</c>. <c>xunit.runner.json</c> arranges that:
/// <c>maxParallelThreads: 1</c> with the <c>aggressive</c> algorithm is a single dedicated worker thread, where
/// the default <c>conservative</c> one only limits concurrency and still hops between pool threads.
/// </summary>
internal static class AvaloniaTestApp
{
    private static readonly Lazy<bool> Init = new(() =>
    {
        _ = Avalonia.Threading.Dispatcher.UIThread;
        // Headless, with real Skia drawing (the bake and bitmap tests read pixels) and the app's own Application,
        // so App.axaml's Fluent theme styles ListBox and the rest. A window built here never reaches a real
        // screen, and MouseDown/MouseMove/MouseUp reach it as real input.
        AppBuilder.Configure<Sholto.Interface.MainUI.App>()
            .UseSkia()
            .UseHarfBuzz()
            // The app's bundled font, as Program.BuildAvaloniaApp registers it. Without it Fluent's "fonts:Inter#Inter"
            // falls back to whatever the machine has, and text measures differently from the real app.
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();
        // Avalonia's asset loader fills its assembly cache on first use without a lock, so concurrent first
        // opens from parallel test classes intermittently miss. Open one asset here, inside the lock.
        Avalonia.Platform.AssetLoader.Open(new Uri("avares://Sholto.Interface.MainUI/Themes/defaults.json")).Dispose();
        return true;
    });

    public static void EnsureStarted() => _ = Init.Value;
}
