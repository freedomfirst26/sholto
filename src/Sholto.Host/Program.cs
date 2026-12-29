using Avalonia;
using Avalonia.Threading;
using Microsoft.Extensions.Options;
using System;
using System.Reflection;
using Sholto.Data.Logging;
using Sholto.Host.Configuration;
using Sholto.Host.Crash;
using Sholto.Host.Logging;
using Sholto.Host.Stacks;

namespace Sholto.Host;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Crash logging first, so nothing that throws during start-up goes unrecorded. The UI thread's dispatcher
        // is attached only after Avalonia's platform setup: reading Dispatcher.UIThread any earlier would fix a
        // null dispatcher for the whole process.
        var crashLogs = new CrashLogLocatorFactory().AppData();
        // Not from SholtoOptions: reading that can fail, and nothing may run before the crash logging is up.
        var captureOptions = Options.Create(new ErrorCaptureOptions());
        var version = new CrashAppVersion(Assembly.GetEntryAssembly());
        // A fatal runtime error (an access violation, say) reaches no handler: the runtime prints it to stderr and
        // aborts. So stderr goes to a file of this run's own. Before the first use of Console.Error, which keeps the
        // descriptor it finds.
        var errorNames = new RunErrorFileNames();
        var errorCapture = new RunErrorCapture(crashLogs, errorNames, new LinuxStandardErrorRedirect(),
            new TailErrorOutputMirror(Environment.ProcessId, captureOptions), version, TimeProvider.System, Environment.ProcessId);
        errorCapture.Start();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => errorCapture.MarkClosedNormally();

        var crashSources = new CrashSources();
        var crashWriter = new CrashLogWriter(crashLogs, version, TimeProvider.System);
        var crashHook = new CrashHook(crashSources, crashWriter, Console.Error);
        crashHook.Install();
        // What earlier runs left in their files becomes crash log entries, before the notice looks for the newest.
        var lastRun = new LastRunRecovery(crashLogs, errorNames, new FatalErrorFinder(captureOptions),
            new RunLogTail(crashLogs, new DailyLogNames()), crashWriter, crashHook, captureOptions).Recover();
        new CrashLogNotice(crashLogs, Console.Out).Announce();

        IRenderingModeOrderFactory orderFactory = new RenderingModeOrderFactory();
        var renderingModes = orderFactory.Create(Environment.GetEnvironmentVariable("SHOLTO_RENDERER"));
        // The exit code is not 0 when the sound engine could not be used.
        Environment.ExitCode = BuildAvaloniaApp(renderingModes, new AppStackFactory(crashLogs,
                new StartFacts(version.Version, string.Join(", ", renderingModes), lastRun)))
            .AfterPlatformServicesSetup(_ => crashSources.AttachUiThread(Dispatcher.UIThread))
            .StartWithClassicDesktopLifetime(args);
    }

    // Framework-forced entry point (the Avalonia designer calls it): default rendering order.
    public static AppBuilder BuildAvaloniaApp() =>
        BuildAvaloniaApp(new RenderingModeOrderFactory().Create(null),
            new AppStackFactory(new CrashLogLocatorFactory().AppData()));

    // Static only because Main (forced) is static.
    private static AppBuilder BuildAvaloniaApp(X11RenderingMode[] renderingModes, IAppStackFactory appStacks)
        // The entry point picks the world: LiveEntities = real FLX4, real window,
        // real view model. Avalonia's Configure<TApp>(Func<TApp>) overload is what
        // lets App take constructor dependencies at all — see ISholtoEntities.
        //
        // AppStackFactory.CreateStartup() composes SholtoStackFactory and runs Build() inside this factory lambda — BEFORE
        // Initialize() and OnFrameworkInitializationCompleted, ahead of even
        // StartWithClassicDesktopLifetime's own setup. Avalonia's docs say nothing
        // here may touch Avalonia types or expect a SynchronizationContext; every
        // leaf SholtoStack builds was checked against that rule — see its class doc.
        => AppBuilder.Configure(() => new Sholto.Interface.MainUI.App(appStacks.CreateStartup()))
            .UsePlatformDetect()
            // No Vulkan by default: a Vulkan driver hang never throws, so Avalonia never falls back and the
            // window stays blank (seen on v1.4.0, NVIDIA RTX 3070, GPU memory nearly full). Opt in with
            // SHOLTO_RENDERER=vulkan. Egl first because Avalonia's default { Glx, Software } often silently
            // falls back to Software on NVIDIA proprietary.
            .With(new X11PlatformOptions
            {
                RenderingMode = renderingModes,
            })
            // Skia's GPU resource cache defaults to 28 MB; a deck's baked waveform bitmap
            // larger than half of that is drawn tiled and re-uploaded every frame. The
            // ceiling comes from RenderingOptions (see there for the numbers).
            // Only the rendering ceiling is read here, so its options get a stateless console log factory of
            // their own; the app's one is built in AppStackFactory.Create.
            .With(new SkiaOptions
            {
                MaxGpuResourceSizeBytes = new SholtoOptions(new ConsoleLogFactory(Console.Out), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).Rendering.Value.MaxGpuResourceSizeBytes,
            })
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
