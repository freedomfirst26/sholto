namespace Sholto.Data.RekordboxImport;

/// <summary>What a finished rekordbox import brought across.
/// <para><paramref name="SongsInFile"/> is how many songs the XML lists and <paramref name="SongsMatched"/> how many
/// were found in the library; <paramref name="NotFound"/> holds the decoded rekordbox paths of the rest, in file
/// order. The <c>...Added</c> and <c>...Set</c> counts are what this run wrote (a re-import adds 0 for what is
/// already there). <paramref name="GridsSkipped"/> counts variable-tempo grids, which are not imported.
/// <paramref name="CratesCreated"/> and <paramref name="CratesUpdated"/> count playlists turned into new crates or
/// appended to same-name ones, and <paramref name="CrateSongsAdded"/> the songs added to them.</para></summary>
public readonly record struct RekordboxImportReport(
    int SongsInFile,
    int SongsMatched,
    string[] NotFound,
    int HotCuesAdded,
    int MemoryCuesAdded,
    int SavedLoopsAdded,
    int CuePointsSet,
    int GridsImported,
    int GridsSkipped,
    int RatingsSet,
    int CratesCreated,
    int CratesUpdated,
    int CrateSongsAdded);
