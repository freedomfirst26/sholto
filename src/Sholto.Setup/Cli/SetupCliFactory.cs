using Sholto.App.Setup;
using Sholto.App.Setup.Releases;

namespace Sholto.Setup.Cli;

/// <summary>
/// The composition root of sholto-setup: the real console, folders and environment of this machine. The flow's steps
/// are composed by <see cref="SetupFlowFactory"/>.
/// </summary>
public sealed class SetupCliFactory : ISetupCliFactory
{
    private const string SholtoDirVariable = "SHOLTO_DIR";
    private const string CiVariable = "CI";
    private const string ReleasesApiVariable = "SHOLTO_RELEASES_API";

    public ISetupCli Create()
    {
        var options = new SetupOptionsFactory().Create(Environment.GetEnvironmentVariable(ReleasesApiVariable));
        var layouts = new InstallLayoutFactory(options,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify));
        var output = Console.Out;
        var interactive = !Console.IsInputRedirected && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CiVariable));
        var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

        return new SetupCli(
            new SetupArgumentsFactory(),
            new SetupFlowFactory(options, http, layouts, output, Console.In, interactive),
            layouts,
            output,
            AppContext.BaseDirectory,
            Environment.GetEnvironmentVariable(SholtoDirVariable));
    }
}
