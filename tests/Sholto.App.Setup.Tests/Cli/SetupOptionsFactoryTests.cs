using Sholto.Setup.Cli;

namespace Sholto.App.Setup.Tests.Cli;

public sealed class SetupOptionsFactoryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Without_the_switch_releases_come_from_GitHub(string? releasesApi)
    {
        Assert.Equal(new SetupOptions().ReleasesApi, new SetupOptionsFactory().Create(releasesApi).ReleasesApi);
    }

    [Fact]
    public void The_switch_replaces_the_releases_endpoint_without_a_trailing_slash()
    {
        var options = new SetupOptionsFactory().Create(" http://127.0.0.1:8765/releases/ ");

        Assert.Equal("http://127.0.0.1:8765/releases", options.ReleasesApi);
        Assert.Equal(new SetupOptions().Repository, options.Repository);
    }
}
