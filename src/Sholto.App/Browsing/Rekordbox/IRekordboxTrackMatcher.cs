using Sholto.Data.Library;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Browsing.Rekordbox;

/// <summary>Finds each rekordbox song in the library's catalog: the exact path, then the same path ignoring case,
/// then the same file name with the most equal trailing folders (a tie split by length, which also decides when no folder but a
/// disc folder such as "CD1" is shared). Several rekordbox songs may
/// match one catalog song.</summary>
public interface IRekordboxTrackMatcher
{
    /// <summary>One match per rekordbox song, in the same order.</summary>
    IReadOnlyList<RekordboxMatch> Match(IReadOnlyList<RekordboxTrack> tracks, IReadOnlyList<TrackSummary> catalog);
}
