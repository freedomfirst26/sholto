using Sholto.App.Library.Import;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Browsing.Rekordbox;

/// <summary>Turns rekordbox playlists into crates of matched library songs.</summary>
public interface ICrateImportFactory
{
    /// <summary>One crate per playlist that has a matched song, named "Folder / Playlist"; <paramref name="idOf"/>
    /// gives the library id of a rekordbox TrackID, or null when it was not found. Songs are de-duplicated and kept in
    /// playlist order. A playlist named like Sholto's own All Tracks crate is renamed "All Tracks (rekordbox)".</summary>
    IReadOnlyList<CrateImport> Create(IReadOnlyList<RekordboxPlaylist> playlists, Func<string, Guid?> idOf);
}
