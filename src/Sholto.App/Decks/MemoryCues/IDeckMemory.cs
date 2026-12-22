using Sholto.App.Library.Markers;
using Sholto.Data.Cues;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>The memory cues and saved loops of each deck's loaded track: save (MEMORY), call (CUE/LOOP CALL or a
/// click), delete, and edit them, kept in step with what is saved for the track. Publishes <c>DeckMemoryChanged</c>
/// after every change and <c>MarkerAdded</c> when MEMORY saves a point. Needs the database; until
/// <see cref="Attach"/> it does nothing.</summary>
public interface IDeckMemory
{
    /// <summary>The database is up: from now on a track that finishes loading gets its saved memory points.</summary>
    void Attach(IMemoryPointStore store);

    /// <summary>The deck's memory points, sorted by start; empty with no track or before they were read.</summary>
    IReadOnlyList<MemoryPoint> PointsOf(int deck);

    /// <summary>MEMORY. A loop running: save it as a saved loop, unless the same loop (±1 ms at both ends) is saved
    /// already. Otherwise save a memory cue at the playhead (snapped), unless one lies within the call tolerance.</summary>
    void Save(int deck);

    /// <summary>CUE/LOOP CALL with no loop running: jump to the previous / next memory point (no wrap). A memory cue
    /// seeks there and leaves the deck playing or paused; a saved loop seeks to its start and engages.</summary>
    void Call(int deck, CallDirection direction);

    /// <summary>Call one memory point by its id, as <see cref="Call"/> does; an unknown id does nothing.</summary>
    void CallPoint(int deck, int id);

    /// <summary>DELETE: the saved loop that is running, else the point CUE/LOOP CALL last jumped to, else a point
    /// within the call tolerance of the playhead; else nothing.</summary>
    void DeleteCalled(int deck);

    /// <summary>Change a point (matched by id): a moved start or end is snapped when snapping is on; a loop whose
    /// end is at or before its start is refused. Making a saved loop active clears the track's other active loop.</summary>
    void Update(int deck, MemoryPoint point);

    /// <summary>Delete one point by its id; an unknown id does nothing.</summary>
    void Delete(int deck, int id);

    /// <summary>Re-read the deck's points from the store and publish them (after the grid moved them).</summary>
    Task ReloadAsync(int deck);
}
