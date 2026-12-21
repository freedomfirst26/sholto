using System.Text.RegularExpressions;
using Sholto.App.Library.Crates;
using Sholto.App.Library.Import;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Browsing.Rekordbox;

/// <inheritdoc cref="ICrateImportFactory"/>
public sealed class CrateImportFactory : ICrateImportFactory
{
    private const string Separator = " / ";
    private const string AllTracksRenamed = CrateNames.AllTracks + " (rekordbox)";

    public IReadOnlyList<CrateImport> Create(IReadOnlyList<RekordboxPlaylist> playlists, Func<string, Guid?> idOf)
    {
        var crates = new List<CrateImport>();
        foreach (var playlist in playlists)
        {
            var ids = playlist.TrackIds.Select(idOf).OfType<Guid>().Distinct().ToList();
            if (ids.Count == 0) continue;
            crates.Add(new CrateImport(NameOf(playlist), ids));
        }
        return crates;
    }

    private string NameOf(RekordboxPlaylist playlist)
    {
        var name = Collapse(string.Join(Separator, playlist.FolderPath.Append(playlist.Name)));
        return string.Equals(name, CrateNames.AllTracks, StringComparison.OrdinalIgnoreCase) ? AllTracksRenamed : name;
    }

    private string Collapse(string text) => Regex.Replace(text, @"\s+", " ").Trim();
}
