using Sholto.App.Library.Markers;

namespace Sholto.App.Decks.MarkerGrid;

/// <summary>Moves every saved position of a deck's track (memory cues, saved loop ends, hot cues, the cue point) with
/// the beatgrid when the DJ adjusts it (nudge, fine nudge, BPM edit, two-point grid, reset), then re-reads them so the
/// screen and the pads show where they went. Loading or re-analysing a track never moves them. Needs the database;
/// until <see cref="Attach"/> it does nothing.</summary>
public interface IDeckGridFollower
{
    /// <summary>The database is up: from now on a grid adjustment rewrites the track's saved positions.</summary>
    void Attach(IMarkerGridStore store);
}
