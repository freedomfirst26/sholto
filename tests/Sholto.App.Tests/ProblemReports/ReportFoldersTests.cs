using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

/// <summary>A report goes to the desktop's own Downloads folder, whatever it is called, else to the home folder.</summary>
public sealed class ReportFoldersTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("sholto-home").FullName;

    public void Dispose() => Directory.Delete(_home, recursive: true);

    private IReadOnlyList<string> InOrder() => new ReportFolders(_home, Path.Combine(_home, ".config")).InOrder();

    private void UserFolders(string line)
    {
        Directory.CreateDirectory(Path.Combine(_home, ".config"));
        File.WriteAllText(Path.Combine(_home, ".config", "user-dirs.dirs"), "# made by the desktop\nXDG_DESKTOP_DIR=\"$HOME/Bureau\"\n" + line + "\n");
    }

    [Fact]
    public void The_translated_downloads_folder_comes_first()
    {
        var downloads = Directory.CreateDirectory(Path.Combine(_home, "Téléchargements")).FullName;
        UserFolders("XDG_DOWNLOAD_DIR=\"$HOME/Téléchargements\"");

        Assert.Equal([downloads, _home], InOrder());
    }

    [Fact]
    public void Without_named_folders_it_is_Downloads()
    {
        var downloads = Directory.CreateDirectory(Path.Combine(_home, "Downloads")).FullName;

        Assert.Equal([downloads, _home], InOrder());
    }

    [Fact]
    public void A_downloads_folder_that_is_not_there_is_passed_over()
    {
        UserFolders("XDG_DOWNLOAD_DIR=\"/mnt/unplugged\"");

        Assert.Equal([_home], InOrder());
    }
}
