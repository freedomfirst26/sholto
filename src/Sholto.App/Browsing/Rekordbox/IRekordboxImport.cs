using Sholto.App.Library.Import;
using Sholto.Data.Messaging;
using Sholto.Data.RekordboxImport;

namespace Sholto.App.Browsing.Rekordbox;

/// <summary>Settings ▸ Import rekordbox library…: reads a rekordbox XML export, matches its songs to the library and
/// brings across cues, loops, grids, ratings and playlists, reporting through <see cref="RekordboxImportChanged"/>.
/// Needs the database; until <see cref="Attach"/> a command is refused.</summary>
public interface IRekordboxImport : ICommandHandler<ImportRekordboxLibrary>
{
    /// <summary>The database is up: from now on an import can write through <paramref name="store"/>. App thread.</summary>
    void Attach(ILibraryImportStore store);
}
