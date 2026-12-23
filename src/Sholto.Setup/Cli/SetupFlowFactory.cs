using Sholto.App.ExternalTools.Discovery;
using Sholto.App.ExternalTools.Realtime;
using Sholto.App.GpuPack;
using Sholto.App.Setup;
using Sholto.App.Setup.AppMenu;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Cleanup;
using Sholto.App.Setup.Dependencies;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Flow;
using Sholto.App.Setup.Gpu;
using Sholto.App.Setup.Output;
using Sholto.App.Setup.Processes;
using Sholto.App.Setup.Realtime;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Verification;

namespace Sholto.Setup.Cli;

/// <summary>
/// Composes the installer's steps. One <see cref="HttpClient"/> serves every download and
/// the GitHub API; its timeout is infinite because <see cref="VerifiedDownloader"/> owns stall detection.
/// <paramref name="interactive"/> says a person is at a terminal (stdin not redirected, <c>CI</c> unset); the
/// console may ask only then, and never under <c>--yes</c>.
/// </summary>
public sealed class SetupFlowFactory(
    SetupOptions options,
    HttpClient http,
    IInstallLayoutFactory layouts,
    TextWriter output,
    TextReader input,
    bool interactive) : ISetupFlowFactory
{
    private const string ApplicationsFolder = "applications";

    private readonly SetupOptions _options = options;
    private readonly HttpClient _http = http;
    private readonly IInstallLayoutFactory _layouts = layouts;
    private readonly TextWriter _output = output;
    private readonly TextReader _input = input;
    private readonly bool _interactive = interactive;

    public ISetupFlow Create(SetupRequest request)
    {
        var console = new SetupConsole(_output, _input, _interactive && !request.AssumeYes);
        var runner = new ProcessRunner();
        var finder = new ExternalToolFinder(new ExternalToolOptionsFactory(new ExternalToolCatalog()).FromEnvironment());
        var userName = Environment.UserName;
        var cleaner = new ScratchCleaner();
        var downloader = new VerifiedDownloader(_http, cleaner, console, _options);
        var zip = new ZipEntryExtractor(new GlobRegexFactory());
        var manifest = new GpuPackManifestFactory().Create(new GpuPackManifestResource().Read());
        var pack = new GpuPackFolderFactory().Create(manifest);
        var driver = new NvidiaSmiDriverProbe(runner, _options);
        var version = new InstalledVersion();

        return new SetupFlow(
            new GitHubReleaseFinder(_http, console, new ReleaseAssetFactory(), _options),
            _layouts,
            new RunningAppGuard(new SystemProcessList()),
            new AppFolderInstaller(downloader, new TarGzExtractor(), version, cleaner, console, _options),
            version,
            new LinuxRuntimeDependencies(runner, finder, console, _options),
            new GpuPackInstaller(manifest, pack, driver, downloader, zip, cleaner, console),
            new GpuPackStatus(manifest, pack, driver),
            new LinuxRealtimeGroupOffer(new PipeWireRealtimeGroup(PipeWireRealtimeGroup.SystemLimitsDir),
                new LinuxGroupMembership(LinuxGroupMembership.SystemGroupFile, LinuxGroupMembership.SystemProcSelfStatus, userName),
                runner, console, userName),
            new LinuxDesktopEntry(new DesktopEntryFactory(_options), runner, finder, _options,
                Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), ApplicationsFolder)),
            new AppLauncher(),
            new StemSelfTest(runner, console, _options, ExternalToolNames.StemWorker),
            new GpuPinChecker(manifest, downloader, zip, cleaner, console),
            console);
    }

    private string Folder(Environment.SpecialFolder folder) =>
        Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
}
