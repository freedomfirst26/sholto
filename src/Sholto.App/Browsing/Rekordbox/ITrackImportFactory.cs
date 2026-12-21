using Sholto.App.Library.Import;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Browsing.Rekordbox;

/// <summary>Turns one rekordbox song's marks and grid into what the import writes for the matched library song.</summary>
public interface ITrackImportFactory
{
    /// <summary>Hot cues (pads 0-7, a loop's start), memory cues and saved loops (names kept), the first load cue,
    /// and a steady-tempo grid. Fade-in and fade-out marks are skipped.</summary>
    TrackImport Create(RekordboxTrack track, Guid trackId);
}
