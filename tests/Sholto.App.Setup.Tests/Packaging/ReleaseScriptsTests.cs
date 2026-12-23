using System.Text.RegularExpressions;
using Sholto.App.ExternalTools.Discovery;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.App.Setup.Tests.Packaging;

/// <summary>The release ships sholto-setup and nothing else installs: no PowerShell script is left, release.yml publishes
/// the installer under the asset names the bootstrap and the docs use, the archive names it publishes
/// are the ones <see cref="SetupOptions"/> downloads, and the two remaining Linux scripts only hand over to sholto-setup.</summary>
public sealed class ReleaseScriptsTests
{
    private readonly string[] _skippedFolders = ["bin", "obj", ".git"];

    [Fact]
    public void No_powershell_script_is_left()
    {
        var scripts = PowerShellScripts(new DirectoryInfo(new RepoFolder().Path)).ToList();

        Assert.True(scripts.Count == 0, "PowerShell scripts left: " + string.Join(", ", scripts));
    }

    [Fact]
    public void Release_publishes_the_linux_installer()
    {
        var workflow = Read(".github/workflows/release.yml");

        Assert.Contains("dotnet publish src/Sholto.Setup/Sholto.Setup.csproj", workflow);
        Assert.Contains("setup_asset: sholto-setup-linux-x64", workflow);
        Assert.DoesNotContain("windows", workflow);
        Assert.Contains("${{ env.SETUP_ASSET }}", workflow);
    }

    [Fact]
    public void Release_publishes_the_mcp_bridge_the_way_it_publishes_the_installer()
    {
        const string setup = "dotnet publish src/Sholto.Setup/Sholto.Setup.csproj";
        const string bridge = "dotnet publish src/Sholto.McpBridge/Sholto.McpBridge.csproj";
        var lines = Read(".github/workflows/release.yml").Split('\n').Select(line => line.Trim()).ToList();

        var installer = Assert.Single(lines, line => line.StartsWith(setup, StringComparison.Ordinal));
        Assert.Contains(installer.Replace(setup, bridge), lines);
        Assert.True(lines.FindIndex(line => line.StartsWith(bridge, StringComparison.Ordinal))
                    < lines.FindIndex(line => line.StartsWith("tar -C dist", StringComparison.Ordinal)), "published after the archive is made");
    }

    [Fact]
    public void The_bridge_ships_under_the_name_setup_looks_for()
    {
        Assert.Contains($"<AssemblyName>{ExternalToolNames.McpBridge}</AssemblyName>",
            Read("src/Sholto.McpBridge/Sholto.McpBridge.csproj"));
    }

    [Fact]
    public void Setup_downloads_the_archive_names_release_publishes()
    {
        var workflow = Read(".github/workflows/release.yml");
        var options = new SetupOptions();

        Assert.Equal(options.LinuxArchive, AliasOf(workflow, "linux-x64"));
    }

    [Fact]
    public void The_bootstrap_fetches_the_linux_installer()
    {
        Assert.Contains("releases/latest/download/sholto-setup-linux-x64", Read("get-sholto.sh"));
    }

    [Fact]
    public void The_bootstrap_can_fetch_the_installer_from_elsewhere_for_a_test_or_an_RC()
    {
        Assert.Contains("url=\"${SHOLTO_SETUP_URL:-https://", Read("get-sholto.sh"));
    }

    [Fact]
    public void The_bootstrap_stays_a_bootstrap()
    {
        var script = Read("get-sholto.sh");

        Assert.True(script.TrimEnd('\n').Split('\n').Length <= 25, "get-sholto.sh has grown past 25 lines");
        foreach (var word in new[] { "apt-get", "sha256", "tar ", "usermod", ".desktop" })
            Assert.DoesNotContain(word, script);
    }

    [Fact]
    public void Install_sh_hands_over_to_sholto_setup()
    {
        var script = Read("install.sh");

        Assert.Contains("sholto-setup\" deps", script);
        foreach (var word in new[] { "ffmpeg", "sholto-deps", "install-deps" })
            Assert.DoesNotContain(word, script);
    }

    /// <summary>The version-less alias a matrix entry uploads: <c>sholto-{platform}.{ext}</c>.</summary>
    private string AliasOf(string workflow, string rid)
    {
        var entry = Regex.Match(workflow, $@"- rid: {Regex.Escape(rid)}\n\s+platform: (\S+)\n\s+ext: (\S+)");
        Assert.True(entry.Success, $"release.yml has no {rid} matrix entry with platform and ext");
        return $"sholto-{entry.Groups[1].Value}.{entry.Groups[2].Value}";
    }

    private IEnumerable<string> PowerShellScripts(DirectoryInfo folder)
    {
        foreach (var file in folder.EnumerateFiles("*.ps1"))
            yield return Path.GetRelativePath(new RepoFolder().Path, file.FullName);
        foreach (var child in folder.EnumerateDirectories())
        {
            if (_skippedFolders.Contains(child.Name)) continue;
            foreach (var script in PowerShellScripts(child))
                yield return script;
        }
    }

    /// <summary>The file's text with CR stripped, so a CRLF checkout compares the same as LF.</summary>
    private string Read(string file) => File.ReadAllText(new RepoFolder().Combine(file)).Replace("\r", "");
}
