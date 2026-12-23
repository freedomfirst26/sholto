namespace Sholto.App.ExternalTools.Tests.Discovery;

public class ExternalToolOptionsTests
{
    private readonly IExternalToolOptionsFactory _optionsFactory = new ExternalToolOptionsFactory(new ExternalToolCatalog());

    [Fact]
    public void Linux_searches_the_users_and_the_systems_bin_folders()
    {
        var linux = _optionsFactory.Linux();
        Assert.Contains(linux.SearchDirectories, d => d.EndsWith("/.local/bin"));
        Assert.Contains("/usr/local/bin", linux.SearchDirectories);
        Assert.Contains("/usr/bin", linux.SearchDirectories);
    }

    [Fact]
    public void Defaults_carry_every_tool_name()
    {
        // The old MadmomName/StemWorkerName/FfmpegName scalars (and
        // the model dir) are gone from ExternalToolOptions — the tool list is
        // now a single collection, and the stem model dir moved to
        // StemWorkerTool.ModelDir (an adapter-owned output-layout fact, not a
        // machine fact this type should carry). The list itself now comes from
        // ExternalToolCatalog.
        var options = _optionsFactory.Linux();
        Assert.Equal(new ExternalToolCatalog().All, options.Tools);
    }

    [Fact]
    public void Linux_setup_command_runs_from_the_sholto_folder() =>
        Assert.Equal("./sholto-setup", _optionsFactory.Linux().SetupCommand);

    [Fact]
    public void Environment_overrides_keep_the_setup_command()
    {
        var before = Environment.GetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable);
        Environment.SetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable, Path.GetTempPath());
        try
        {
            var options = _optionsFactory.FromEnvironment();
            Assert.Equal(Path.GetTempPath(), options.CacheRoot);
            Assert.Equal(_optionsFactory.Linux().SetupCommand, options.SetupCommand);
            Assert.NotEqual("", options.SetupCommand);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable, before);
        }
    }
}
