using Sholto.Data.Messaging;

namespace Sholto.Data.RekordboxImport;

/// <summary>Import the rekordbox collection XML at <paramref name="XmlPath"/> (rekordbox: File ▸ Export Collection
/// in xml format) into the library: cues, loops, grids, ratings and playlists of songs already in the music folder.
/// Running it again never duplicates anything and never overwrites the DJ's own edits. Reported by
/// <see cref="RekordboxImportChanged"/>.</summary>
public readonly record struct ImportRekordboxLibrary(string XmlPath, Origin Origin) : ICommand;
