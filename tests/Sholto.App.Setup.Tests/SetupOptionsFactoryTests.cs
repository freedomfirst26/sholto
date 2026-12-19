namespace Sholto.App.Setup.Tests;

public sealed class SetupOptionsFactoryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Without_the_switch_the_releases_come_from_GitHub(string? releasesApi)
    {
        var options = new SetupOptionsFactory().Create(releasesApi);

        Assert.Equal(new SetupOptions().ReleasesApi, options.ReleasesApi);
    }

    [Fact]
    public void The_switch_points_the_release_lookup_elsewhere_without_a_trailing_slash()
    {
        var options = new SetupOptionsFactory().Create("http://127.0.0.1:8765/releases/");

        Assert.Equal("http://127.0.0.1:8765/releases", options.ReleasesApi);
        Assert.Equal(new SetupOptions().LinuxArchive, options.LinuxArchive);
    }
}
