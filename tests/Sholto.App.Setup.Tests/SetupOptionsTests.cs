namespace Sholto.App.Setup.Tests;

/// <summary>Pins every <see cref="SetupOptions"/> default to the value the installer scripts used.</summary>
public sealed class SetupOptionsTests
{
    [Fact]
    public void Defaults_are_todays_values()
    {
        var options = new SetupOptions();

        Assert.Equal("freedomfirst26/sholto", options.Repository);
        Assert.Equal("https://api.github.com/repos/freedomfirst26/sholto/releases", options.ReleasesApi);
        Assert.Equal("https://github.com/freedomfirst26/sholto/releases", options.ReleasesPage);
        Assert.Equal("sholto-setup", options.UserAgent);
        Assert.Equal("sholto-linux-x64.tar.gz", options.LinuxArchive);
        Assert.Equal(["ffmpeg", "libpulse0", "libfontconfig1", "libglib2.0-0"], options.AptPackages);
        Assert.Equal("/usr/lib/x86_64-linux-gnu", options.LinuxLibraryDir);
        Assert.Equal("sholto", options.LinuxInstallFolder);
        Assert.Equal(".version", options.VersionFileName);
        Assert.Equal("sholto.png", options.IconFileName);
        Assert.Equal("Sholto", options.MenuName);
        Assert.Equal("DJ software for the Pioneer DDJ-FLX4", options.MenuComment);
        Assert.Equal("AudioVideo;Audio;Music;", options.DesktopCategories);
        Assert.Equal(3, options.DownloadAttempts);
        Assert.Equal(TimeSpan.FromMinutes(2), options.DownloadStallTimeout);
        Assert.Equal(TimeSpan.FromMinutes(30), options.SelfTestTimeout);
        Assert.Equal(TimeSpan.FromSeconds(10), options.DriverProbeTimeout);
        Assert.Equal(["install-deps.sh", "sholto-deps.sh", "get-sholto.sh"], options.RetiredLinuxFiles);
    }

    [Fact]
    public void Another_repository_moves_the_api_and_the_page()
    {
        var options = new SetupOptions { Repository = "someone/fork" };

        Assert.Equal("https://api.github.com/repos/someone/fork/releases", options.ReleasesApi);
        Assert.Equal("https://github.com/someone/fork/releases", options.ReleasesPage);
    }
}
