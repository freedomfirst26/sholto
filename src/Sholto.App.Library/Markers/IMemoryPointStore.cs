using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Library.Markers;

/// <summary>The memory cues and saved loops saved per track: unlimited, coloured, optionally named, at most
/// one saved loop per track active. Positions in track seconds.</summary>
public interface IMemoryPointStore
{
    /// <summary>The track's memory cues and saved loops (never its hot cues or cue point), earliest start first.
    /// A point saved without a colour reads as Red (memory cue) or Orange (saved loop).</summary>
    Task<IReadOnlyList<MemoryPoint>> ListAsync(Guid trackId);

    /// <summary>Save a new point: a saved loop when <paramref name="endSec"/> is given, else a memory cue.
    /// Returns it with its new id, no name and not active.</summary>
    Task<MemoryPoint> AddAsync(Guid trackId, double startSec, double? endSec, CueColour colour);

    /// <summary>Rewrite a point's start, end, colour, name and active flag. Making it the active loop clears
    /// the flag on the track's other points in the same save. Nothing happens when the id is not one of this
    /// track's memory points.</summary>
    Task UpdateAsync(Guid trackId, MemoryPoint point);

    /// <summary>Delete a point; nothing happens when the id is not one of this track's memory points.</summary>
    Task DeleteAsync(Guid trackId, int id);
}
