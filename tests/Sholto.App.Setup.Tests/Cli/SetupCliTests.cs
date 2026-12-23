using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.Setup.Cli;

namespace Sholto.App.Setup.Tests.Cli;

public sealed class SetupCliTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingSetupFlowFactory _flows = new();
    private readonly StringWriter _output = new();

    public void Dispose() => _temp.Dispose();

    private SetupCli Cli() => new(
        new SetupArgumentsFactory(),
        _flows,
        new InstallLayoutFactory(new SetupOptions(), _temp.Path),
        _output,
        _temp.Path,
        sholtoDir: null);

    [Fact]
    public async Task A_usage_error_exits_2_with_the_usage()
    {
        var exit = await Cli().RunAsync(["--fast"], CancellationToken.None);

        Assert.Equal(SetupExitCodes.Usage, exit);
        Assert.Contains("sholto-setup: unknown option --fast", _output.ToString());
        Assert.Contains("Usage: sholto-setup", _output.ToString());
        Assert.Empty(_flows.Requests);
    }

    [Fact]
    public async Task Help_exits_0()
    {
        var exit = await Cli().RunAsync(["--help"], CancellationToken.None);

        Assert.Equal(SetupExitCodes.Ok, exit);
        Assert.StartsWith("Usage: sholto-setup", _output.ToString());
        Assert.Empty(_flows.Requests);
    }

    [Theory]
    [InlineData("install", "install")]
    [InlineData("deps", "deps")]
    [InlineData("check-pins", "check-pins")]
    public async Task Each_verb_runs_on_the_flow(string verb, string call)
    {
        _flows.Flow.Exit = SetupExitCodes.Failed;

        var exit = await Cli().RunAsync([verb], CancellationToken.None);

        Assert.Equal(SetupExitCodes.Failed, exit);
        Assert.Equal([call], _flows.Flow.Calls);
    }

    [Fact]
    public async Task Verify_checks_the_Sholto_beside_this_program()
    {
        await Cli().RunAsync(["verify"], CancellationToken.None);

        Assert.Equal(["verify " + _temp.Path], _flows.Flow.Calls);
    }

    [Fact]
    public async Task Verify_with_a_dir_checks_that_install()
    {
        var dir = Path.Combine(_temp.Path, "elsewhere");

        await Cli().RunAsync(["verify", "--dir", dir], CancellationToken.None);

        Assert.Equal(["verify " + dir], _flows.Flow.Calls);
    }

    [Fact]
    public async Task No_verb_beside_Sholto_runs_deps()
    {
        File.WriteAllText(Path.Combine(_temp.Path, "Sholto"), "");

        await Cli().RunAsync([], CancellationToken.None);

        Assert.Equal(["deps"], _flows.Flow.Calls);
    }

    [Fact]
    public async Task Yes_reaches_the_flow_factory()
    {
        await Cli().RunAsync(["install", "-y", "--no-run"], CancellationToken.None);

        var request = Assert.Single(_flows.Requests);
        Assert.True(request.AssumeYes);
        Assert.True(request.NoRun);
    }
}
