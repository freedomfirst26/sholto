namespace Sholto.App.Setup;

/// <summary>Every tunable value of sholto-setup, each default equal to what the installer scripts used.
/// A plain object with settable properties: the setup's composition root builds it, tests override single values.</summary>
public sealed class SetupOptions
{
    private const string GitHubApi = "https://api.github.com/repos";
    private const string GitHubSite = "https://github.com";
    private const string Releases = "releases";

    /// <summary>The GitHub repository releases come from, as owner/name.</summary>
    public string Repository { get; set; } = "freedomfirst26/sholto";

    /// <summary>The GitHub REST endpoint that lists the repository's releases.</summary>
    public string ReleasesApi
    {
        get => field ?? $"{GitHubApi}/{Repository}/{Releases}";
        set;
    }

    public string ReleasesPage => $"{GitHubSite}/{Repository}/{Releases}";

    /// <summary>The User-Agent sent with every request (GitHub's API refuses requests without one).</summary>
    public string UserAgent { get; set; } = "sholto-setup";

    /// <summary>The version-less Linux release asset.</summary>
    public string LinuxArchive { get; set; } = "sholto-linux-x64.tar.gz";

    /// <summary>The apt packages the app needs at run time on Linux.</summary>
    public IReadOnlyList<string> AptPackages { get; set; } = ["ffmpeg", "libpulse0", "libfontconfig1", "libglib2.0-0"];

    /// <summary>Where the system's 64-bit libraries live on Debian/Ubuntu (libpulse is looked for here).</summary>
    public string LinuxLibraryDir { get; set; } = "/usr/lib/x86_64-linux-gnu";

    /// <summary>The install folder on Linux, under the home folder.</summary>
    public string LinuxInstallFolder { get; set; } = "sholto";

    /// <summary>The file in the install folder that records the installed release tag.</summary>
    public string VersionFileName { get; set; } = ".version";

    /// <summary>The app-menu icon file shipped in the release.</summary>
    public string IconFileName { get; set; } = "sholto.png";

    /// <summary>The app-menu entry's name.</summary>
    public string MenuName { get; set; } = "Sholto";

    /// <summary>The Linux app-menu entry's comment.</summary>
    public string MenuComment { get; set; } = "DJ software for the Pioneer DDJ-FLX4";

    /// <summary>The Linux app-menu entry's categories.</summary>
    public string DesktopCategories { get; set; } = "AudioVideo;Audio;Music;";

    /// <summary>How many times one download is tried before it counts as failed.</summary>
    public int DownloadAttempts { get; set; } = 3;

    /// <summary>A download that receives no bytes for this long is abandoned (and retried).</summary>
    public TimeSpan DownloadStallTimeout { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>The longest the post-install self-test may run.</summary>
    public TimeSpan SelfTestTimeout { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>The longest the NVIDIA driver probe (nvidia-smi) may run.</summary>
    public TimeSpan DriverProbeTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Script files older Linux tarballs left in the install folder; removed on install.</summary>
    public IReadOnlyList<string> RetiredLinuxFiles { get; set; } = ["install-deps.sh", "sholto-deps.sh", "get-sholto.sh"];
}
