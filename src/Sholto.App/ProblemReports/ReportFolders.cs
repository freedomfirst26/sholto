namespace Sholto.App.ProblemReports;

/// <summary>See <see cref="IReportFolders"/>: the desktop's Downloads folder, then the home folder. Downloads because every
/// file manager lists it and a browser's upload window usually opens near it, while many Linux desktops show nothing that
/// lies in the Desktop folder. Its name is translated, so it is read from <c>user-dirs.dirs</c>.</summary>
public sealed class ReportFolders(string homeFolder, string configFolder) : IReportFolders
{
    private const string UserFoldersFile = "user-dirs.dirs";
    private const string DownloadKey = "XDG_DOWNLOAD_DIR=";
    private const string HomeVariable = "$HOME";
    private const string DefaultDownloads = "Downloads";

    private readonly string _homeFolder = homeFolder;
    private readonly string _configFolder = configFolder;

    public IReadOnlyList<string> InOrder() =>
        [.. new[] { Downloads(), _homeFolder }.Where(Directory.Exists).Distinct(StringComparer.Ordinal)];

    private string Downloads()
    {
        try
        {
            var line = File.ReadLines(Path.Combine(_configFolder, UserFoldersFile))
                .LastOrDefault(l => l.StartsWith(DownloadKey, StringComparison.Ordinal));
            if (line is not null)
            {
                var value = line[DownloadKey.Length..].Trim().Trim('"');
                var folder = value.StartsWith(HomeVariable, StringComparison.Ordinal) ? _homeFolder + value[HomeVariable.Length..] : value;
                if (Path.IsPathRooted(folder))
                    return folder;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // No such file: a desktop without named folders.
        }
        return Path.Combine(_homeFolder, DefaultDownloads);
    }
}
